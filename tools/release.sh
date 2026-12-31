#!/usr/bin/env bash
# Publishes Deep Ore: pushes main and attaches the built DLL to a GitHub release.
# Needs a token with Contents: Read and write. Set GH_PUSH_TOKEN, or fall back to GITHUB_TOKEN.
set -euo pipefail

TOKEN="${GH_PUSH_TOKEN:-${GITHUB_TOKEN:-}}"
REPO="ssigor1050/stellardrive-deep-ore"
VERSION="$(python3 -c 'import json; print(json.load(open("Mods/mod.json"))["version"])')"
TAG="v${VERSION}"
API="https://api.github.com/repos/${REPO}"

if [ -z "$TOKEN" ]; then
  echo "no token: set GH_PUSH_TOKEN" >&2
  exit 1
fi

python3 tools/meshgen.py >/dev/null
python3 tools/pack.py
dotnet run -c Release --project tests
dotnet build -c Release

git push "https://x-access-token:${TOKEN}@github.com/${REPO}.git" main

release="$(curl -s -H "Authorization: Bearer $TOKEN" "$API/releases/tags/$TAG")"
if ! printf '%s' "$release" | grep -q '"id"'; then
  curl -s -X POST -H "Authorization: Bearer $TOKEN" "$API/releases" \
    -d "{\"tag_name\":\"$TAG\",\"name\":\"$VERSION\",\"body\":\"Deep Ore $VERSION. Rocks give ore; crusher, concentrator and furnace turn it back into metal.\"}" \
    >/dev/null
  release="$(curl -s -H "Authorization: Bearer $TOKEN" "$API/releases/tags/$TAG")"
fi

id="$(printf '%s' "$release" | python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])')"
for asset in bin/Release/DeepOre.dll Mods/mod.json Mods/Thumbnail.png; do
  name="$(basename "$asset")"
  curl -s -X DELETE -H "Authorization: Bearer $TOKEN" "$API/releases/assets/$(curl -s -H "Authorization: Bearer $TOKEN" "$API/releases/$id/assets" | python3 -c "import json,sys; print(next((a['id'] for a in json.load(sys.stdin) if a['name']=='$name'), ''))")" >/dev/null 2>&1 || true
  curl -s -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/octet-stream" \
    --data-binary "@$asset" "https://uploads.github.com/repos/${REPO}/releases/$id/assets?name=$name" >/dev/null
  echo "attached $name"
done
echo "released $TAG"
