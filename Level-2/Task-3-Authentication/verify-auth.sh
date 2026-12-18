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

# Exercise actual JWT middleware with independently signed tokens.
jwt_token() {
  python3 - "$1" "$2" "$3" "$4" <<'PY'
import base64, hashlib, hmac, json, os, sys, time
role, permission, variant, expiry = sys.argv[1:]
def enc(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode()
header = enc(json.dumps({"alg":"HS256","typ":"JWT"}).encode())
claims = {"sub":"ci-user","iss":"auth-ci","aud":"auth-ci","exp":int(time.time())+int(expiry),"role":role}
if permission != "-": claims["permission"] = permission
if variant == "issuer": claims["iss"] = "wrong"
if variant == "audience": claims["aud"] = "wrong"
payload = enc(json.dumps(claims).encode())
data = header+"."+payload
key = os.environ["Jwt__SigningKey"] if variant != "signature" else "incorrect-signing-key"
print(data+"."+enc(hmac.new(key.encode(),data.encode(),hashlib.sha256).digest()))
PY
}
check_token() {
  local expected="$1" path="$2" token="$3" actual
  actual=$(curl -sS -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $token" "$ASPNETCORE_URLS$path")
  [[ "$actual" == "$expected" ]] || { echo "$path expected $expected got $actual"; exit 1; }
  echo "PASS authenticated $path ($actual)"
}
user=$(jwt_token User - valid 300)
admin=$(jwt_token Admin reports.read valid 300)
check_token 200 /api/me "$user"
check_token 403 /api/admin "$user"
check_token 403 /api/reports "$user"
check_token 200 /api/admin "$admin"
check_token 200 /api/reports "$admin"
check_token 403 /api/reports "$(jwt_token Admin - valid 300)"
check_token 403 /api/admin "$(jwt_token User reports.read valid 300)"
check_token 200 /api/reports "$(jwt_token User reports.read valid 300)"
for variant in issuer audience signature; do
  check_token 401 /api/me "$(jwt_token Admin reports.read "$variant" 300)"
done
check_token 401 /api/me "$(jwt_token Admin reports.read valid -60)"
# A bearer token cannot substitute for the external sign-in cookie.
check_token 401 /api/auth/external/complete "$admin"

# Verify sensitive external endpoints never permit caching, including failures.
for endpoint in /api/auth/external/Google /api/auth/external/Microsoft /api/auth/external/Unknown /api/auth/external/complete; do
  headers=$(curl -sS -D - -o /dev/null "$ASPNETCORE_URLS$endpoint")
  # Cookie sign-out may add no-cache and other directives; require no-store as a complete directive.
  printf '%s\n' "$headers" | tr -d '\r' | grep -Ei '^cache-control:' | cut -d: -f2- | tr ',' '\n' | grep -Ei '^[[:space:]]*no-store[[:space:]]*
    echo "FAIL missing no-store: $endpoint"; exit 1;
  }
  echo "PASS no-store $endpoint"
done
 >/dev/null || {
    echo "FAIL missing no-store: $endpoint"; exit 1;
  }
  echo "PASS no-store $endpoint"
done
