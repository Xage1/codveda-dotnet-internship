#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/AuthApi"
export Jwt__Issuer=auth-ci
export Jwt__Audience=auth-ci
export Jwt__SigningKey="$(openssl rand -hex 32)"
export ConnectionStrings__Auth='Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused'
export ExternalProviders__Google__Enabled=false
export ExternalProviders__Microsoft__Enabled=false
export ASPNETCORE_URLS=http://127.0.0.1:5199
log=$(mktemp)
dotnet bin/Release/net10.0/AuthApi.dll >"$log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat "$log"; rm -f "$log"' EXIT
for i in {1..30}; do
  if curl -fsS "$ASPNETCORE_URLS/health" >/dev/null 2>&1; then break; fi
  sleep 1
done
check() {
  local expected="$1" path="$2" actual
  actual=$(curl -sS -o /dev/null -w '%{http_code}' "$ASPNETCORE_URLS$path")
  [[ "$actual" == "$expected" ]] || { echo "$path expected $expected got $actual"; exit 1; }
  echo "PASS $path ($actual)"
}
check 200 /health
check 401 /api/me
check 401 /api/admin
check 401 /api/reports
check 404 /api/auth/external/Google
check 404 /api/auth/external/Microsoft
check 404 /api/auth/external/Unknown
check 401 /api/auth/external/complete
# No database or live identity provider is required for these negative cases.
