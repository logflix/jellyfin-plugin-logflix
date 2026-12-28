#!/usr/bin/env bash
# Builds the package of the version in build.yaml, and the repository manifest with it and all earlier
# versions, into artifacts/release. Publishes nothing.
set -euo pipefail
cd "$(dirname "$0")/.."

releases=${RELEASES_URL:-https://github.com/logflix/jellyfin-plugin-logflix/releases}
out=artifacts/release
rm -rf "$out"
mkdir -p "$out"

# Also checks that build.yaml has the version of the project.
dotnet test
package=$(jprm plugin build . --output "$out" | tail -n 1)
file=$(basename "$package")
version=${file#logflix_}
version=${version%.zip}

# Only a missing manifest means that this is the first release. After any other error it would lose the earlier versions.
status=$(curl --silent --show-error --location --output "$out/manifest.json" --write-out '%{http_code}' "$releases/latest/download/manifest.json")
case $status in
  200) ;;
  404) echo '[]' > "$out/manifest.json" ;;
  *) echo "Could not read the current manifest: HTTP $status" >&2; exit 1 ;;
esac
jprm repo add --plugin-url "$releases/download/v$version/$file" "$out/manifest.json" "$package"

rm "$package".*
echo "Built version $version in $out"
