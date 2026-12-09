"""Prepare lossless PGK migration using the owner's local Git and gh session.

No token is requested, printed or stored. This command never pushes, publishes,
changes repository visibility, or deletes the legacy source.
Python 3.12+, Git and authenticated GitHub CLI are required.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import subprocess

SOURCE = "gs-applabs/Pagkosmia-Logotechnia"
DEST = "gs-applabs/Pagkosmia-Logotechnia-App"
MIGRATION = "integration/full-public-corpus"
EXPECTED_BASE = "22402f52bcb95a03f47e0f789e4ab40bfbe4ed20"


def run(*args, cwd=None, output=None):
    if output is not None:
        with output.open("wb") as stream:
            subprocess.run(args, cwd=cwd, stdout=stream, check=True)
        return b""
    return subprocess.check_output(args, cwd=cwd)


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def verified_asset(path, asset):
    expected = asset.get("digest")
    return (path.is_file() and path.stat().st_size == asset["size"]
            and isinstance(expected, str) and expected.startswith("sha256:")
            and sha256(path) == expected[7:].lower())


def safe_path(root, name):
    rel = PurePosixPath(name)
    if rel.is_absolute() or not rel.parts or any(p in (".", "..") or "\\" in p or ":" in p for p in rel.parts):
        raise ValueError(f"Unsafe path: {name}")
    result = root.joinpath(*rel.parts)
    if not result.resolve().is_relative_to(root.resolve()):
        raise ValueError(f"Path escapes workspace: {name}")
    return result


def entries(mirror, revision):
    raw = run("git", "ls-tree", "-r", "-z", "--full-tree", revision, cwd=mirror)
    for entry in raw.split(b"\0"):
        if not entry:
            continue
        meta, name = entry.split(b"\t", 1)
        mode, kind, oid = meta.decode("ascii").split()
        yield {"path": name.decode("utf-8"), "mode": mode, "kind": kind, "oid": oid}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, required=True)
    args = parser.parse_args()
    root = args.workspace.resolve()
    root.mkdir(parents=True, exist_ok=True)
    if any(root.iterdir()):
        raise SystemExit("Use a new empty workspace to avoid overwriting backups.")
    run("gh", "auth", "status")
    mirror = root / "legacy.git"
    run("git", "clone", "--mirror", f"https://github.com/{SOURCE}.git", str(mirror))
    run("git", "fsck", "--full", cwd=mirror)
    run("git", "merge-base", "--is-ancestor", EXPECTED_BASE, "refs/heads/main", cwd=mirror)
    source_head = run("git", "rev-parse", "refs/heads/main", cwd=mirror).decode().strip()
    refs = run("git", "for-each-ref", "--format=%(refname) %(objectname)", cwd=mirror).decode().splitlines()
    bundle = root / "legacy-all-refs.bundle"
    run("git", "bundle", "create", str(bundle), "--all", cwd=mirror)
    run("git", "bundle", "verify", str(bundle), cwd=mirror)
    release_pages = json.loads(run("gh", "api", "--paginate", "--slurp", f"repos/{SOURCE}/releases?per_page=100"))
    releases = [release for page in release_pages for release in page]
    asset_records = []
    for release in releases:
        for asset in release["assets"]:
            folder = root / "release-backup" / str(release["id"]) / str(asset["id"])
            folder.mkdir(parents=True)
            name = asset["name"]
            if PurePosixPath(name).name != name or "\\" in name:
                raise ValueError("Invalid asset name")
            path = safe_path(folder, name)
            try:
                run("gh", "api", "-H", "Accept: application/octet-stream",
                    f"repos/{SOURCE}/releases/assets/{asset['id']}", output=path)
            except subprocess.CalledProcessError:
                path.unlink(missing_ok=True)
            if not verified_asset(path, asset):
                path.unlink(missing_ok=True)
                run("gh", "release", "download", release["tag_name"], "--repo", SOURCE,
                    "--pattern", name, "--dir", str(folder))
            if not verified_asset(path, asset):
                raise ValueError(f"Asset verification failed or digest unavailable: {asset['id']}")
            asset_records.append({"tag": release["tag_name"], "draft": release["draft"],
                                  "id": asset["id"], "name": name, "bytes": asset["size"],
                                  "sha256": sha256(path), "local": str(path.relative_to(root))})
    # Clone the single active public source; do not bring legacy application code into its build.
    public = root / "public"
    run("git", "clone", f"https://github.com/{DEST}.git", str(public))
    run("git", "switch", "-c", MIGRATION, "--track", f"origin/{MIGRATION}", cwd=public)
    public_head = run("git", "rev-parse", "HEAD", cwd=public).decode().strip()
    public_entries = {item["path"]: item for item in entries(public, "HEAD")}
    source_entries = list(entries(mirror, source_head))
    # Preserve exact missing files for review outside the public worktree.
    # Do not overwrite divergent application files or publish anything automatically.
    pending = root / "review-files"
    pending.mkdir()
    status = []
    for item in source_entries:
        name = item["path"]
        existing = public_entries.get(name)
        if existing and existing["oid"] == item["oid"] and existing["mode"] == item["mode"]:
            state = "exact-public"
        elif item["kind"] != "blob" or item["mode"] not in ("100644", "100755"):
            state = "special-git-entry-backup-only"
        else:
            path = safe_path(pending, name)
            path.parent.mkdir(parents=True, exist_ok=True)
            run("git", "cat-file", "blob", item["oid"], cwd=mirror, output=path)
            actual = run("git", "hash-object", "--no-filters", str(path), cwd=mirror).decode().strip()
            if actual != item["oid"]:
                raise ValueError(f"Git blob mismatch: {name}")
            state = "review-conflict" if existing else "review-missing"
        status.append({**item, "state": state})
    # Record branch-only paths and differing blob identities; all refs are in the bundle.
    branch_inventory = {}
    for refline in refs:
        ref, oid = refline.split(" ", 1)
        if ref.startswith("refs/heads/"):
            branch_inventory[ref] = {"head": oid, "entries": list(entries(mirror, oid))}
    report = {"sourceHead": source_head, "publicHead": public_head, "source": SOURCE,
              "destination": DEST, "refs": refs, "bundleSha256": sha256(bundle),
              "assets": asset_records, "sourceFiles": status, "branches": branch_inventory,
              "publication": "NOT_PERFORMED", "deletion": "NOT_PERFORMED"}
    (root / "migration-report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Verified local backup and review inventory:", root / "migration-report.json")
    print("Review rights, secret exposure, conflicts and branch-only content before public import.")
    print("Do not delete the source until public readback and recoverable backup are independently verified.")


if __name__ == "__main__":
    main()
