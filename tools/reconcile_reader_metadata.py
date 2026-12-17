"""Read-only local R80/R260 catalogue reconciliation, with explicit provenance.

Both historical indexes must match independently recorded SHA-256 pins.
An optional current candidate is a comparison input, not a certified R376.
Reports contain private metadata: keep them outside the input corpus and
do not publish without distribution review.
"""
import argparse
import json
from pathlib import Path, PurePosixPath
import unicodedata

try:
    from .recover_r260_reader_index import PINS, MAX_MEMBER_BYTES, require, sha, strict_json
except ImportError:
    from recover_r260_reader_index import PINS, MAX_MEMBER_BYTES, require, sha, strict_json

R80_INDEX = "15a10e1d70c5c4c7ac9626a565f5de1d2fd6a32372b02865901546f9bf4e181b"
FIELDS = ("Title", "Author", "Series", "Genre", "OriginalTitle", "OriginalLanguage",
          "Source", "SourceLabel", "Year", "Timeline", "Path")
COVERAGE = ("OriginalBlocks", "GreekAligned", "GreekBlocks")
GROUPS = {"cases", "lupin", "hugo", "verne", "classics"}


def normalize(value):
    return " ".join("".join(c for c in unicodedata.normalize("NFD", value.casefold())
                            if not unicodedata.combining(c)).split())


def valid_id(value):
    return (isinstance(value, str) and len(value.split("/")) == 2
            and value.split("/")[0] in GROUPS and value.split("/")[1] not in {"", ".", ".."}
            and all(c not in value for c in "\\:\x00")
            and not any(ord(c) < 32 for c in value))


def load_index(path, expected=None):
    require(path.is_file() and not path.is_symlink(), "Index must be a regular file")
    with path.open("rb") as stream:
        raw = stream.read(MAX_MEMBER_BYTES + 1)
    require(len(raw) <= MAX_MEMBER_BYTES, "Index exceeds size bound")
    digest = sha(raw)
    if expected is not None:
        require(digest == expected, "Historical index pin mismatch")
    data = strict_json(raw)
    require(isinstance(data, dict) and isinstance(data.get("Works"), list), "Invalid index")
    works = {}
    paths = set()
    for w in data["Works"]:
        require(isinstance(w, dict) and valid_id(w.get("Id")), "Invalid work identity")
        ident = w["Id"]
        require(ident not in works, "Duplicate work ID: " + ident)
        path_value = w.get("Path")
        require(isinstance(path_value, str), "Invalid work path")
        if path_value:
            require(path_value == ident + ".json" and path_value not in paths, "Invalid or duplicate work path: " + ident)
            paths.add(path_value)
        for key in FIELDS:
            if key in ("Year", "Timeline"):
                require(type(w.get(key, 0)) is int, "Invalid numeric metadata: " + ident)
            else:
                require(isinstance(w.get(key, ""), str), "Invalid string metadata: " + ident)
        for key in COVERAGE:
            require(type(w.get(key)) is int and w[key] >= 0, "Invalid coverage: " + ident)
        require(w["GreekAligned"] <= min(w["GreekBlocks"], w["OriginalBlocks"]), "Invalid aligned count")
        works[ident] = w
    return works, digest


def classify(field, before, after):
    if before == after:
        return None
    if isinstance(before, str) and isinstance(after, str) and normalize(before) == normalize(after):
        return "orthographic-review"
    if before in ("", 0, None):
        return "metadata-added-review"
    if after in ("", 0, None):
        return "metadata-removed-review"
    if field == "Author":
        return "authorship-review"
    if field == "Path":
        return "text-availability-change"
    return "metadata-changed-review"


def compare(before, after):
    left, right = set(before), set(after)
    changes = []
    summary = {}
    for ident in sorted(left & right):
        old, new = before[ident], after[ident]
        fields = {}
        for field in FIELDS:
            prior, current = old.get(field), new.get(field)
            kind = classify(field, prior, current)
            if kind:
                fields[field] = {"before": prior, "after": current, "status": kind}
                summary[field] = summary.get(field, 0) + 1
        counts = {k: {"before": old[k], "after": new[k]} for k in COVERAGE if old[k] != new[k]}
        if fields or counts:
            changes.append({"workId": ident, "metadata": fields, "coverage": counts})
    return {"beforeEntries": len(left), "afterEntries": len(right),
            "commonIds": len(left & right), "addedIds": sorted(right-left),
            "removedIds": sorted(left-right), "changedWorks": len(changes),
            "changedMetadataCounts": summary, "changes": changes,
            "sourceRightsVerified": False, "workClassificationVerified": False}


def reconcile(r80, r260, candidate=None):
    old, old_hash = load_index(r80, R80_INDEX)
    base, base_hash = load_index(r260, PINS["wpf-index.json"])
    report = {
        "schema": "pgk-reader-metadata-reconciliation-v1",
        "inputs": {"R80": old_hash, "R260": base_hash},
        "R80_to_R260": compare(old, base),
        "productionR376Verified": False,
        "editorialCertification": False,
        "distributionApproved": False,
    }
    if candidate is not None:
        current, current_hash = load_index(candidate)
        report["inputs"]["unverifiedCandidate"] = current_hash
        report["R260_to_unverifiedCandidate"] = compare(base, current)
    return report


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--r80-index", type=Path, required=True)
    p.add_argument("--r260-index", type=Path, required=True)
    p.add_argument("--candidate-index", type=Path)
    p.add_argument("--output", type=Path, required=True)
    args = p.parse_args()
    output = args.output.resolve()
    for source in (args.r80_index, args.r260_index, args.candidate_index):
        if source is not None:
            require(not output.is_relative_to(source.resolve().parent), "Keep report outside input metadata directories")
    result = reconcile(args.r80_index, args.r260_index, args.candidate_index)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(result, stream, ensure_ascii=False, indent=2)
        stream.write("\n")
    print("Private reconciliation report written; no source, rights or editorial approval.")
