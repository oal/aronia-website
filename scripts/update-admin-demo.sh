#!/usr/bin/env bash
# Rebuilds the start page's editor demo (the real Aronia admin on a fake host, packages/admin/demo in the Aronia repo)
# and copies it into AroniaSite.Cms/wwwroot/admin-demo, which is committed. Usage:
#
#   scripts/update-admin-demo.sh [path to the Aronia repository, default ../podots]
#
# The Aronia repository needs `pnpm install` and its workspace packages built (`pnpm build` at its root) first.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
aronia="$(cd "${1:-$here/../podots}" && pwd)"
target="$here/AroniaSite.Cms/wwwroot/admin-demo"

if [[ ! -f "$aronia/packages/admin/demo/vite.config.ts" ]]; then
  echo "update-admin-demo: no packages/admin/demo in $aronia (pass the Aronia repository's path)" >&2
  exit 1
fi

(cd "$aronia" && pnpm --filter @aronia-cms/admin build:demo)

built="$aronia/artifacts/admin-demo"
if [[ ! -f "$built/index.html" ]]; then
  echo "update-admin-demo: the build wrote no $built/index.html" >&2
  exit 1
fi

rm -rf "$target"
mkdir -p "$target"
cp -R "$built/." "$target/"
commit="$(git -C "$aronia" rev-parse --short HEAD)"
[[ -n "$(git -C "$aronia" status --porcelain)" ]] && commit="$commit-dirty"
echo "update-admin-demo: copied $(find "$target" -type f | wc -l) files from $commit into AroniaSite.Cms/wwwroot/admin-demo"
