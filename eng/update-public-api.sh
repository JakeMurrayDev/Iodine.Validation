#!/usr/bin/env bash
set -euo pipefail
project="${1:?usage: eng/update-public-api.sh <project-dir>}"
file="$project/PublicAPI.Unshipped.txt"
out="$(dotnet build "$project" --no-incremental 2>&1 || true)"
added="$(printf '%s\n' "$out" | grep -o "RS0016: Symbol '.*' is not part of the declared public API" | sed -E "s/^RS0016: Symbol '(.*)' is not part of the declared public API$/\1/" | sort -u || true)"
if [ -n "$added" ]; then
  { cat "$file"; printf '%s\n' "$added"; } | grep -v '^#nullable enable$' | sed '/^$/d' | sort -u > "$file.tmp"
  { echo '#nullable enable'; cat "$file.tmp"; } > "$file"
  rm "$file.tmp"
fi
printf '%s\n' "$out" | grep -E "error|warning" | grep -v RS0016 | sort -u || true
