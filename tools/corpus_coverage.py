"""One coverage definition for the indexed corpus, including Greek originals."""


def has_text(row, language):
    value = row.get(language) if language else None
    return isinstance(value, str) and bool(value.strip())


def count_blocks(rows, language):
    """Return (source, aligned Greek, Greek). Greek originals use el for both."""
    return (
        sum(has_text(row, language) for row in rows),
        sum(has_text(row, language) and has_text(row, 'el') for row in rows),
        sum(has_text(row, 'el') for row in rows),
    )


def require_target(original, aligned, target):
    """Never accept a stale or inflated aligned count, or changed source count."""
    expected = target['originalBlocks']
    minimum = target['minimumAlignedGreekBlocks']
    if not 0 <= minimum <= expected:
        raise ValueError('Invalid translation target')
    if original != expected:
        raise ValueError('Original count changed')
    if not minimum <= aligned <= original:
        raise ValueError('Stale or invalid translation coverage')
