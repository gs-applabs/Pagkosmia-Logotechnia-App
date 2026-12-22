"""Unsigned software inventory and build receipt for the existing PGK QA build.

No network, package install, signing, release, or corpus redistribution.
The published .deps.json is the component evidence; the installed receipt is
the file-level evidence. They are complementary, not a vulnerability scan.
"""
import argparse
import hashlib
import json
import re
from pathlib import Path, PurePosixPath
from urllib.parse import quote

WPF_HASH = "7dba792bc8721780ef1f405ce485a4e7798d7ae316d3dfbfe58b5049a9c086ab"
INTRO_HASH = "2c282e6347563b6db58bab4bd5a49230d8f5ece1220b62a8714fc81e22046074"
APP = "PGK.Desktop.Wpf"
HEX = re.compile(r"[a-f0-9]{64}\Z")
SCOPES = {"synthetic isolated install QA", "local installed payload QA"}


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def read_json(path):
    def unique(pairs):
        result = {}
        for key, value in pairs:
            require(key not in result, "duplicate JSON field: " + key)
            result[key] = value
        return result
    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2, sort_keys=True) + "\n", encoding="utf-8")


def inventory(receipt):
    require(receipt["scope"] in SCOPES, "unexpected QA scope")
    require(receipt["algorithm"] == "SHA256", "wrong receipt algorithm")
    entries = receipt["entries"]
    require(isinstance(entries, list) and len(entries) > 0, "empty payload")
    require(receipt["files"] == receipt["matched"] == len(entries), "incomplete installed receipt")
    files = {}
    seen = set()
    for entry in entries:
        name = entry["path"]
        p = PurePosixPath(name)
        require(name == p.as_posix() and not p.is_absolute() and ".." not in p.parts
                and name != "." and "\\" not in name and ":" not in name, "unsafe payload path")
        require(name.casefold() not in seen, "ambiguous payload path")
        seen.add(name.casefold())
        require(type(entry["bytes"]) is int and entry["bytes"] >= 0
                and HEX.fullmatch(entry["sha256"]), "invalid file evidence")
        files[name] = entry
    require(receipt["bytes"] == sum(x["bytes"] for x in entries), "inconsistent payload size")
    return files


def bind_file(files, root, name, expected=None):
    entry = files.get(name)
    require(entry is not None, "missing installed evidence: " + name)
    path = root / name
    actual = digest(path)
    require(path.stat().st_size == entry["bytes"] and actual == entry["sha256"],
            "published bytes differ from installed receipt: " + name)
    if expected is not None:
        require(actual == expected, "pinned payload differs: " + name)
    return actual


def split_key(key):
    name, separator, version = key.rpartition("/")
    require(bool(separator and name and version), "invalid dependency identity")
    return name, version


def properties(**values):
    return [{"name": "pgk:" + name, "value": str(value)} for name, value in values.items()]


def bom_from_deps(deps, version, wpf_hash):
    target_name = deps["runtimeTarget"]["name"]
    require(target_name.endswith("/win-x64"), "unexpected runtime target")
    target = deps["targets"][target_name]
    libraries = deps["libraries"]
    require(isinstance(target, dict) and target, "empty runtime dependency target")
    refs, by_name, components = {}, {}, []
    root = None
    for key in sorted(target):
        name, resolved = split_key(key)
        info = libraries[key]
        kind = info["type"]
        ref = "pgk:deps:" + key
        require(name.casefold() not in by_name, "ambiguous runtime component: " + name)
        refs[key] = ref
        by_name[name.casefold()] = key
        if name == APP and kind == "project":
            require(root is None, "duplicate application component")
            root = {"type": "application", "name": APP, "version": version, "bom-ref": ref,
                    "properties": properties(resolvedDependencyVersion=resolved)}
            continue
        component = {"type": "framework" if kind == "runtimepack" else "library",
                     "name": name, "version": resolved, "bom-ref": ref,
                     "properties": properties(depsLibraryType=kind)}
        if kind == "package":
            component["purl"] = "pkg:nuget/" + quote(name, safe="") + "@" + quote(resolved, safe="")
        # A NuGet metadata digest is not the hash of an installed DLL.
        if info.get("sha512"):
            component["properties"] += properties(depsPackageDigest=info["sha512"])
        if name.casefold() == "opsis.ui.wpf":
            require(resolved in {"0.6.1", "0.6.1.0"}, "wrong WPF dependency identity")
            component["version"] = "0.6.1"
            component["hashes"] = [{"alg": "SHA-256", "content": wpf_hash}]
            component["licenses"] = [{"license": {"id": "MIT"}}]
        components.append(component)
    require(root is not None, "application missing from dependency target")
    wpf_ref = refs.get(by_name.get("opsis.ui.wpf"))
    if wpf_ref is None:
        wpf_ref = "pgk:manual:Opsis.UI.Wpf/0.6.1"
        components.append({"type": "library", "name": "Opsis.UI.Wpf", "version": "0.6.1",
                           "bom-ref": wpf_ref, "hashes": [{"alg": "SHA-256", "content": wpf_hash}],
                           "licenses": [{"license": {"id": "MIT"}}],
                           "properties": properties(evidence="verified direct DLL reference")})
    require("microsoft.web.webview2" in by_name, "WebView2 missing from resolved dependency target")
    edges = {}
    for key, item in target.items():
        depends = set()
        for name, requested in item.get("dependencies", {}).items():
            resolved_key = by_name.get(name.casefold())
            require(resolved_key is not None, "unresolved dependency: " + name)
            # .deps records the selected graph; retain its resolved version.
            require(split_key(resolved_key)[1] == requested, "dependency version mismatch: " + name)
            depends.add(refs[resolved_key])
        edges[refs[key]] = depends
    edges[root["bom-ref"]].add(wpf_ref)
    edges.setdefault(wpf_ref, set())
    return {
        "bomFormat": "CycloneDX", "specVersion": "1.6", "version": 1,
        "metadata": {"component": root, "properties": properties(
            evidence="published runtime target and pinned WPF DLL",
            runtimeTarget=target_name, signature="absent", coverage="incomplete")},
        "components": sorted(components, key=lambda x: x["bom-ref"]),
        "dependencies": [{"ref": ref, "dependsOn": sorted(values)} for ref, values in sorted(edges.items())],
        "compositions": [{"aggregate": "incomplete", "assemblies": [root["bom-ref"]]}],
    }


def create_evidence(root, receipt_path, uninstall_path, installer, sdk, revision, output):
    receipt = read_json(receipt_path)
    uninstall = read_json(uninstall_path)
    files = inventory(receipt)
    require(uninstall["scope"] == receipt["scope"] and uninstall["verified"] is True
            and uninstall["remainingFiles"] == 0, "missing uninstall evidence")
    version = receipt["applicationVersion"]
    require(isinstance(version, str) and version, "missing application version")
    require(re.fullmatch(r"R[0-9]+", revision), "invalid corpus revision")
    source = receipt.get("source") or None
    require(source is None or re.fullmatch(r"[a-f0-9]{40}", source), "invalid source revision")
    require(installer.name == "PGK-CI-Setup.exe", "unexpected QA installer identity")
    require(re.fullmatch(r"\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?", sdk), "invalid SDK version")
    require(("Corpus/CI-FIXTURE.txt" in files) == (receipt["scope"] == "synthetic isolated install QA"),
            "fixture marker and scope disagree")
    deps_name = APP + ".deps.json"
    bind_file(files, root, deps_name)
    bind_file(files, root, APP + ".runtimeconfig.json")
    bind_file(files, root, APP + ".exe")
    wpf = bind_file(files, root, "Opsis.UI.Wpf.dll", WPF_HASH)
    intro = bind_file(files, root, "assets/intro/intro.webm", INTRO_HASH)
    bom = bom_from_deps(read_json(root / deps_name), version, wpf)
    output.mkdir(parents=True, exist_ok=True)
    bom_path = output / "software-bom.cdx.json"
    write_json(bom_path, bom)
    result = {
        "schema": "pgk-distribution-evidence-v1", "scope": receipt["scope"],
        "sourceCommit": source, "sourceCommitBasis": "CI checkout" if source else "unattested local build",
        "applicationVersion": version, "corpusRevisionTarget": revision, "dotnetSdk": sdk,
        "runtimeTarget": bom["metadata"]["properties"][1]["value"],
        "installer": {"name": installer.name, "bytes": installer.stat().st_size,
                      "sha256": digest(installer), "testedExactArtifact": True},
        "installedPayload": {"files": receipt["files"], "bytes": receipt["bytes"],
                             "receiptSha256": digest(receipt_path)},
        "uninstallReceiptSha256": digest(uninstall_path),
        "sbom": {"name": bom_path.name, "sha256": digest(bom_path), "components": len(bom["components"]),
                 "complete": False},
        "pins": {"Opsis.UI.Wpf.dll": wpf, "assets/intro/intro.webm": intro},
        "signed": False, "distributionAuthorized": False,
        "limitations": ["Runtime dependency metadata and direct WPF pin only; not a full supplier SBOM.",
                        "No independent publisher signature, source attestation or vulnerability/license audit.",
                        "Corpus and artwork rights are separate; no production installation or release acceptance."],
    }
    write_json(output / "distribution-evidence.json", result)
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("publish", "receipt", "uninstall", "installer", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--sdk", required=True)
    parser.add_argument("--revision", required=True)
    args = parser.parse_args()
    evidence = create_evidence(args.publish, args.receipt, args.uninstall, args.installer,
                               args.sdk, args.revision, args.output)
    print("PASS unsigned QA distribution evidence:",
          evidence["sbom"]["components"], "components;", evidence["installedPayload"]["files"], "files")


if __name__ == "__main__":
    main()
