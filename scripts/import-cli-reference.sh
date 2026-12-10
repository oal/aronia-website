#!/usr/bin/env bash
# Copies the generated CLI reference from the Aronia repository (docs/reference/cli.md, which a test there keeps in step
# with the CLI) into the docs seed, as the text of the "CLI" reference page. Run it after a release, then apply the seed
# (dotnet aronia seed) or let CI apply it.
#
#   scripts/import-cli-reference.sh [path to the Aronia repo, default ../podots]
set -euo pipefail

repo="${1:-../podots}"
src="$repo/docs/reference/cli.md"
dst="$(dirname "$0")/../seed/docs/ref/cli.md"
[ -f "$src" ] || { echo "No CLI reference at $src" >&2; exit 1; }

# Drop the title (the page has its own heading) and the sentence on how it is regenerated there, and point the links into
# the repository's docs at GitHub.
sed -e '1{/^# /d}' \
    -e 's#Generated from the CLI.s command tree; `ARONIA_UPDATE_SNAPSHOTS=1 dotnet test tests/Aronia.Cli.IntegrationTests` regenerates it, and a test fails while it is stale\. #Generated from the CLI'"'"'s command tree. #' \
    -e 's#](\.\./spec/#](https://github.com/oal/aronia/blob/main/docs/spec/#g' \
    -e 's#](\.\./\.\./#](https://github.com/oal/aronia/blob/main/#g' \
    "$src" | sed -e '/./,$!d' > "$dst"
echo "Wrote $dst"
