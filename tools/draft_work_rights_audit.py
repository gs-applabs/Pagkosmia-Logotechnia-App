"""Build a non-approving, per-work rights review inventory from a local corpus.

The existing verify_distribution_rights.py remains the release gate.
This tool never creates an approved distribution ledger, publishes content,
or treats an author death date or source URL as a redistribution license.
"""
import argparse
import datetime
import json
from pathlib import Path, PurePosixPath
from urllib.parse import urlsplit

try:
    from .verify_distribution_rights import inventory
    from .recover_r260_reader_index import strict_json
except ImportError:
    from verify_distribution_rights import inventory
    from recover_r260_reader_index import strict_json

RULE = {
    "jurisdiction": "GR",
    "rule": "ordinary identified literary authors: life plus 70 years",
    "reference": "https://www.wipo.int/wipolex/en/legislation/details/8757",
    "articles": [29, 30],
    "scope": "screening only; exceptions, editions, moral rights and other territories require review",
}


def source_hint(value):
    if not isinstance(value, str) or not value.strip():
        return "missing"
    try:
        parsed = urlsplit(value)
        if parsed.scheme in {"http", "https"} and parsed.hostname and not parsed.username and not parsed.password:
            return "url-declared-not-reviewed"
    except ValueError:
        pass
    return "non-url-source-needs-review"


def safe_member(value):
    if not isinstance(value, str) or not value or "\\" in value or ":" in value:
        return None
    p = PurePosixPath(value)
    if p.is_absolute() or any(x in {"", ".", ".."} for x in value.split("/")):
        return None
    return p.as_posix()


def term_screen(record, as_of):
    # A record must be explicitly supplied for this work, not inferred from
    # a display credit or a substring match. Joint authors use the latest death.
    if not isinstance(record, dict) or record.get("jurisdiction") != "GR":
        return {"status": "needs-author-and-jurisdiction-evidence"}
    if record.get("ordinaryIdentifiedLiteraryWork") is not True:
        return {"status": "special-term-review-required"}
    people = record.get("authors")
    if not isinstance(people, list) or not people or record.get("allAuthorsConfirmed") is not True:
        return {"status": "incomplete-authorship-evidence"}
    years = []
    identities = set()
    for person in people:
        if not isinstance(person, dict):
            return {"status": "invalid-author-evidence"}
        name = person.get("name")
        year = person.get("deathYear")
        evidence = person.get("evidence")
        if (not isinstance(name, str) or not name.strip() or name.strip().casefold() in identities
                or type(year) is not int or not 1 <= year <= as_of.year
                or not isinstance(evidence, str) or not evidence.strip()):
            return {"status": "incomplete-author-evidence"}
        identities.add(name.strip().casefold())
        years.append(year)
    latest = max(years)
    if latest + 71 > 9999:
        return {"status": "term-out-of-range"}
    date = datetime.date(latest + 71, 1, 1)
    return {
        "status": "ordinary-term-elapsed-review-required" if as_of >= date else "ordinary-term-not-elapsed",
        "latestDeclaredDeathYear": latest,
        "ordinaryTermEndExclusive": date.isoformat(),
        "authorshipEvidence": people,
        "exceptionsReviewed": False,
        "distributionApproved": False,
    }


def audit(corpus, authors, as_of):
    root = corpus.resolve(strict=True)
    hashes = inventory(root)
    index = strict_json((root / "wpf-index.json").read_bytes())
    works = index.get("Works")
    if not isinstance(works, list) or any(not isinstance(w, dict) for w in works):
        raise ValueError("Invalid reader index")
    ids = [w.get("Id") for w in works]
    if any(not isinstance(x, str) or not x.strip() for x in ids) or len(set(ids)) != len(ids):
        raise ValueError("Duplicate or missing work identity")
    if not isinstance(authors, dict) or set(authors) - set(ids):
        raise ValueError("Authorship evidence references unknown work IDs")
    artwork = index.get("Artwork", {})
    if not isinstance(artwork, dict):
        raise ValueError("Invalid artwork mapping")
    # prepare_corpus.py stores original paths as keys and reader-compatible
    # fallback paths as values. Both byte identities require review.
    originals_by_fallback = {}
    for original, fallback in artwork.items():
        if safe_member(original) != original or safe_member(fallback) != fallback:
            raise ValueError("Unsafe artwork mapping")
        originals_by_fallback.setdefault(fallback, []).append(original)
    claimed = {}
    rows = []
    def member(work_id, role, value):
        name = safe_member(value)
        if not name or name not in hashes:
            return {"role": role, "status": "missing-or-unresolved", "path": name}
        claimed.setdefault(name, []).append({"workId": work_id, "role": role})
        return {"role": role, "status": "review-required", "path": name, "sha256": hashes[name]}
    def artwork_members(work_id, role, value):
        name = safe_member(value)
        result = [member(work_id, role, value)]
        if name is None:
            return result
        # A book block may name the original, whereas an index cover names
        # the fallback. Preserve every candidate when the reverse map is
        # ambiguous; never select a rights holder from a similar filename.
        if name in artwork and artwork[name] != name:
            result.append(member(work_id, role + "-reader-fallback", artwork[name]))
        for original in sorted(originals_by_fallback.get(name, [])):
            if original != name:
                result.append(member(work_id, role + "-original", original))
        return result

    for w in works:
        ident = w["Id"]
        path = member(ident, "book-container", w.get("Path"))
        elements = [path]
        elements.extend(artwork_members(ident, "cover", w.get("Cover")))
        elements.extend(artwork_members(ident, "back-cover", w.get("BackCover")))
        if path["status"] == "review-required":
            book = strict_json((root / path["path"]).read_bytes())
            if not isinstance(book, dict) or not isinstance(book.get("blocks"), list):
                raise ValueError("Invalid book container: " + ident)
            for block in book["blocks"]:
                if not isinstance(block, dict):
                    raise ValueError("Invalid book block: " + ident)
                asset = block.get("asset")
                if block.get("kind") in {"art", "figure"} and isinstance(asset, str):
                    elements.extend(artwork_members(ident, "illustration", "figures/" + asset))
        downloads = w.get("Downloads") or []
        if not isinstance(downloads, list):
            raise ValueError("Invalid downloads: " + ident)
        for d in downloads:
            if isinstance(d, dict):
                elements.append(member(ident, "export", d.get("path")))
        rows.append({
            "workId": ident, "title": w.get("Title"), "authorCredit": w.get("Author"),
            "source": w.get("Source"), "sourceStatus": source_hint(w.get("Source")),
            "originalTermScreen": term_screen(authors.get(ident), as_of),
            "components": elements,
            "embeddedRightsReview": {
                "originalEdition": "review-required",
                "greekTranslation": "review-required",
                "otherTranslations": "review-required",
                "introductionsAndSynopses": "review-required",
                "artworkAndTypography": "review-required",
                "databaseAndEditionRights": "review-required",
                "attributionAndIntegrity": "review-required",
            },
            "distributionApproved": False,
        })
    # Every actual byte-bearing member is included, even if it is not referenced
    # by the index; unclaimed assets never disappear from the review scope.
    def unique_references(name):
        return [{"workId": ident, "role": role}
                for ident, role in sorted({(r["workId"], r["role"]) for r in claimed.get(name, [])})]

    files = {name: {"sha256": digest, "references": unique_references(name),
                    "basis": None, "evidence": None, "status": "review-required"}
             for name, digest in hashes.items()}
    return {
        "schema": "pgk-work-rights-review-draft-v1",
        "purpose": "private-rights-review-only",
        "asOf": as_of.isoformat(), "termRule": RULE,
        "indexSha256": hashes["wpf-index.json"],
        "approvedBy": None, "distributionApproved": False,
        "counts": {"catalogueEntries": len(rows), "actualFiles": len(files),
                   "unreferencedFiles": sum(not x["references"] for x in files.values()),
                   "artworkMappings": len(artwork),
                   "unresolvedComponentReferences": sum(c["status"] == "missing-or-unresolved"
                       for row in rows for c in row["components"]),
                   "approvedFiles": 0, "approvedWorks": 0},
        "works": rows, "files": files,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("corpus", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--as-of", type=datetime.date.fromisoformat, required=True)
    parser.add_argument("--authorship-evidence", type=Path)
    args = parser.parse_args()
    root = args.corpus.resolve(strict=True)
    output = args.output.resolve()
    if output.is_relative_to(root):
        raise ValueError("Keep review reports outside the corpus")
    authors = strict_json(args.authorship_evidence.read_bytes()) if args.authorship_evidence else {}
    report = audit(root, authors, args.as_of)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, ensure_ascii=False, indent=2)
        stream.write("\n")
    print(json.dumps(report["counts"], ensure_ascii=False))


if __name__ == "__main__":
    main()
