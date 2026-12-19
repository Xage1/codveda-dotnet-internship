#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/AuthApi"
[[ "${PGDATABASE:-}" == auth_ci && "${PGHOST:-}" == 127.0.0.1 && "${PGPORT:-}" == 55439 ]] || exit 1
psql -X -v ON_ERROR_STOP=1 -f Persistence/schema.sql
export Jwt__Issuer=auth-ci Jwt__Audience=auth-ci
export Jwt__SigningKey="$(openssl rand -hex 32)"
export ConnectionStrings__Auth="Host=$PGHOST;Port=$PGPORT;Database=$PGDATABASE;Username=$PGUSER;Password=$PGPASSWORD"
export ExternalProviders__Google__Enabled=false ExternalProviders__Microsoft__Enabled=false
export ASPNETCORE_URLS=http://127.0.0.1:5198
log=$(mktemp)
dotnet bin/Release/net10.0/AuthApi.dll >"$log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat "$log"; rm -f "$log"' EXIT
for i in {1..30}; do
  if curl -fsS "$ASPNETCORE_URLS/health" >/dev/null 2>&1; then break; fi
  sleep 1
done
python3 - <<'PY'
import json, urllib.request, urllib.error, os, subprocess
base=os.environ["ASPNETCORE_URLS"]
def request(path, expected, data=None, token=None):
    headers={"Content-Type":"application/json"}
    if token: headers["Authorization"]="Bearer "+token
    req=urllib.request.Request(base+path, data=json.dumps(data).encode() if data is not None else None, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=10) as res:
            status, body=res.status,res.read()
    except urllib.error.HTTPError as err:
        status,body=err.code,err.read()
    assert status==expected,(path,status,expected)
    print("PASS",path,status)
    return json.loads(body) if body and status==200 else None
credentials={"email":"ci@example.invalid","password":"Test-only-password-123","role":"Admin"}
request("/api/auth/register",202,credentials)
request("/api/auth/register",202,credentials)
request("/api/auth/login",401,dict(credentials,password="wrong"))
tokens=request("/api/auth/login",200,credentials)
request("/api/me",200,token=tokens["accessToken"])
request("/api/admin",403,token=tokens["accessToken"])
next_tokens=request("/api/auth/refresh",200,{"refreshToken":tokens["refreshToken"]})
assert next_tokens["refreshToken"]!=tokens["refreshToken"]
request("/api/auth/refresh",401,{"refreshToken":tokens["refreshToken"]})
request("/api/auth/refresh",401,{"refreshToken":next_tokens["refreshToken"]})
def sql(query):
    return subprocess.check_output(["psql","-X","-At","-v","ON_ERROR_STOP=1","-c",query],text=True).strip()
assert sql("SELECT count(*) FROM auth_users")=="1"
assert sql("SELECT count(*) FROM auth_users WHERE role='User' AND password_hash IS NOT NULL")=="1"
assert sql("SELECT count(*) FROM auth_refresh_families WHERE revoked_at IS NOT NULL")=="1"
assert sql("SELECT count(*) FROM auth_refresh_sessions")=="2"
print("PASS persistence invariants")

# Two simultaneous uses of the same refresh token must not both succeed.
from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
race_tokens=request("/api/auth/login",200,credentials)
barrier=Barrier(2)
def rotate_once():
    barrier.wait(timeout=5)
    payload=json.dumps({"refreshToken":race_tokens["refreshToken"]}).encode()
    req=urllib.request.Request(base+"/api/auth/refresh",data=payload,headers={"Content-Type":"application/json"})
    try:
        with urllib.request.urlopen(req,timeout=10) as res:
            return res.status,json.loads(res.read())
    except urllib.error.HTTPError as err:
        return err.code,None
with ThreadPoolExecutor(max_workers=2) as pool:
    outcomes=list(pool.map(lambda _: rotate_once(),range(2)))
assert sorted(status for status,_ in outcomes)==[200,401],outcomes
winner=next(body for status,body in outcomes if status==200)
assert winner["refreshToken"] != race_tokens["refreshToken"]
assert sql("SELECT count(*) FROM auth_refresh_families WHERE revoked_at IS NOT NULL")=="2"
assert sql("SELECT count(*) FROM auth_refresh_sessions")=="4"
print("PASS concurrent refresh replay and family revocation")
# The shared credential policy has consumed all ten permits (including refresh).
# Verify rejection, then wait for a fresh fixed window without weakening the policy.
request("/api/auth/login",429,credentials)
import time
time.sleep(61)
# Verify a real database-backed admin login in the next window.
# Promote only the disposable fixture; never expose a public role mutation endpoint.
sql("UPDATE auth_users SET role='Admin' WHERE normalized_email='CI@EXAMPLE.INVALID'")
admin=request("/api/auth/login",200,credentials)
request("/api/admin",200,token=admin["accessToken"])
request("/api/reports",200,token=admin["accessToken"])
assert sql("SELECT count(*) FROM auth_users WHERE role='Admin'")=="1"
print("PASS persisted administrator role and permission issuance")

# External completion must reject requests without a validated temporary cookie.
request("/api/auth/external/complete",401)
# A disabled provider must not initiate a challenge.
request("/api/auth/external/Google",404)
request("/api/auth/external/Microsoft",404)
request("/api/auth/external/Unknown",404)
# Disabled local identities cannot log in or rotate an existing refresh grant.
sql("UPDATE auth_users SET is_enabled=false WHERE normalized_email='CI@EXAMPLE.INVALID'")
request("/api/auth/login",401,credentials)
request("/api/auth/refresh",401,{"refreshToken":admin["refreshToken"]})
print("PASS disabled identity and external endpoint rejection")

# Verify the external identity schema's issuer/subject isolation and constraints.
# This is database verification, not a successful OIDC protocol test.
sql("INSERT INTO auth_external_identities (id,user_id,issuer,subject) SELECT gen_random_uuid(),id,'https://accounts.google.com','fixture-subject' FROM auth_users")
sql("INSERT INTO auth_external_identities (id,user_id,issuer,subject) SELECT gen_random_uuid(),id,'https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0','fixture-subject' FROM auth_users")
assert sql("SELECT count(*) FROM auth_external_identities WHERE subject='fixture-subject'")=="2"
assert sql("SELECT count(*) FROM auth_external_identities e JOIN auth_users u ON u.id=e.user_id WHERE e.subject='fixture-subject' AND u.is_enabled")=="0"
def rejects_sql(query):
    result=subprocess.run(["psql","-X","-At","-v","ON_ERROR_STOP=1","-c",query],capture_output=True,text=True)
    assert result.returncode!=0 and "duplicate key" in result.stderr,result.stderr
rejects_sql("INSERT INTO auth_external_identities (id,user_id,issuer,subject) SELECT gen_random_uuid(),id,'https://accounts.google.com','fixture-subject' FROM auth_users")
sql("UPDATE auth_users SET is_enabled=true WHERE normalized_email='CI@EXAMPLE.INVALID'")
assert sql("SELECT count(*) FROM auth_external_identities e JOIN auth_users u ON u.id=e.user_id WHERE e.issuer='https://accounts.google.com' AND e.subject='fixture-subject' AND u.is_enabled AND u.role='Admin'")=="1"
assert sql("SELECT count(*) FROM auth_external_identities WHERE issuer='https://untrusted.example.invalid' AND subject='fixture-subject'")=="0"
print("PASS external identity schema isolation, uniqueness and local role linkage")
PY
