#!/usr/bin/env bash
set -euo pipefail
mkdir -p Browser/wwwroot Dom Tests
cp App.cs Dom.csproj House.cs Dom/
cp Browser.csproj Program.cs Browser/
cp index.html main.js sync.mjs config.json Browser/wwwroot/
cp Tests.csproj Tests/
cp HouseTests.cs Tests/Program.cs
cp SyncTests.mjs Tests/sync.mjs
dotnet run --project Tests -c Release
node Tests/sync.mjs
dotnet publish Browser -c Release
site=Browser/bin/Release/net10.0-browser/publish/wwwroot
for file in index.html _framework/dotnet.js main.js config.json sync.mjs; do
  test -s "$site/$file" || { echo "Missing $file"; exit 1; }
done
sed -i.bak "s/BUILD_TAG/${GITHUB_SHA:-local}/g" "$site/index.html"
rm "$site/index.html.bak"
touch "$site/.nojekyll"
