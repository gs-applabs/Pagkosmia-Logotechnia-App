#!/usr/bin/env bash
# Run only in a clean, authenticated clone of the private translations repository.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
repo=gs-applabs/Pagkosmia-Logotechnia
test "$(gh repo view "$repo" --json visibility --jq .visibility)" = PRIVATE
test -z "$(git status --porcelain)"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
base_commit=$(git rev-parse HEAD)
gh release download data-r180 --repo "$repo" --pattern PGK-R180-translations.zip --dir "$tmp"
git config user.name >/dev/null || git config user.name "PGK corpus materializer"
git config user.email >/dev/null || git config user.email "pgk-corpus@users.noreply.github.com"
publish() {
  local revision="$1" branch="$2" expected="$3"
  shift 3
  local output="$tmp/$revision"
  python -m tools.materialize_text_corpus --base "$tmp/PGK-R180-translations.zip" --output "$output" "$@"
  python - "$output/manifest.json" "$revision" "$expected" <<'PY'
import json,sys
m=json.load(open(sys.argv[1],encoding="utf-8"))
assert m["revision"]==sys.argv[2]
assert m["rawTextFiles"]==129
assert m["counts"]["originalBlocks"]==128943
assert m["counts"]["alignedGreekBlocks"]==int(sys.argv[3])
PY
  if git ls-remote --exit-code --heads origin "$branch" >/dev/null; then
    git fetch --depth=1 origin "$branch"
    git show "FETCH_HEAD:data/corpus/$revision/manifest.json" | cmp - "$output/manifest.json"
  else
    git switch --detach "$base_commit"
    test ! -e "data/corpus/$revision"
    mkdir -p data/corpus
    mv "$output" "data/corpus/$revision"
    git add -f -- "data/corpus/$revision"
    git commit -m "Materialize verified $revision literary corpus"
    git push origin "HEAD:refs/heads/$branch"
    test "$(git ls-remote origin "refs/heads/$branch" | cut -f1)" = "$(git rev-parse HEAD)"
    git switch --detach "$base_commit"
  fi
  echo "REMOTE_VERIFIED $branch"
}
publish R180 corpus/r180-text 105239
publish R202 corpus/r202-text 108428 --recovery
