#!/usr/bin/env bash
# One-time local development bootstrap. Generates src/Sanaa.Api/appsettings.Development.json
# with a freshly generated JWT key and demo-seed passwords, builds the frontend into the
# API's wwwroot, and restores/builds the backend. No production secrets are stored anywhere.
set -euo pipefail
cd "$(dirname "$0")/.."

command -v dotnet >/dev/null || { echo "dotnet SDK 8 is required"; exit 1; }
command -v npm >/dev/null || { echo "Node.js 18+ is required"; exit 1; }

CFG=src/Sanaa.Api/appsettings.Development.json
if [ -f "$CFG" ]; then
  echo "$CFG already exists; leaving it untouched."
else
  JWT=$(head -c 48 /dev/urandom | base64 | tr -d '=+/')
  ADMIN_PW=$(head -c 9 /dev/urandom | base64 | tr -d '=+/')Aa1
  DEMO_PW=$(head -c 9 /dev/urandom | base64 | tr -d '=+/')Aa1
  cat > "$CFG" <<JSON
{
  "Database": { "Provider": "Sqlite", "ConnectionString": "Data Source=sanaa-dev.db" },
  "Jwt": { "Key": "$JWT", "Issuer": "Sanaa", "Audience": "Sanaa" },
  "Seed": {
    "Enabled": true,
    "AdminEmail": "admin@sanaa.local",
    "AdminPassword": "$ADMIN_PW",
    "DemoPassword": "$DEMO_PW"
  }
}
JSON
  echo "Generated $CFG"
  echo "Local dev admin login:    admin@sanaa.local / $ADMIN_PW"
  echo "Local dev demo password:  $DEMO_PW  (customer1-3@sanaa.local, craftsman1-8@sanaa.local)"
  echo "(Stored only in $CFG, which is git-ignored.)"
fi

echo "== Building frontend =="
(cd src/sanaa-web && npm install && npm run build)
mkdir -p src/Sanaa.Api/wwwroot
rm -rf src/Sanaa.Api/wwwroot/*
cp -r src/sanaa-web/dist/* src/Sanaa.Api/wwwroot/

echo "== Building backend =="
dotnet build src/Sanaa.Api -v q --nologo

echo "Done. Run: cd src/Sanaa.Api && ASPNETCORE_ENVIRONMENT=Development dotnet run"
