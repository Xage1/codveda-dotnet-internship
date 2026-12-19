#!/usr/bin/env python3
"""MVC lifecycle verification against an explicitly isolated EAMS test instance.

Requires Python 3 standard library, migrated test DB and at least one eligible
asset fixture. Run only against the --test-api instance on localhost:5081.
Creates three historical maintenance records; use disposable fixtures/database.
"""
import datetime
from decimal import Decimal
import http.cookiejar
import json
import re
import urllib.parse
import urllib.request
import urllib.error
from html.parser import HTMLParser

BASE = "http://127.0.0.1:5081"

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

client = urllib.request.build_opener(
    urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect())

def request(path, data=None):
    assert path.startswith("/") and not path.startswith("//")
    body = None if data is None else urllib.parse.urlencode(data).encode()
    try:
        with client.open(urllib.request.Request(BASE + path, data=body), timeout=30) as r:
            return r.status, r.headers, r.read().decode()
    except urllib.error.HTTPError as r:
        return r.code, r.headers, r.read().decode()

def get(path):
    status, _, body = request(path)
    assert status == 200, (path, status, body[:300])
    return body

def api(path):
    return json.loads(get("/api/" + path))

class Form(HTMLParser):
    def __init__(self, html):
        super().__init__()
        self.token = None
        self.assets = []
        self.select = False
        self.feed(html)
    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        if tag == "input" and a.get("name") == "__RequestVerificationToken":
            self.token = a.get("value")
        if tag == "select":
            self.select = a.get("name") == "AssetId"
        if tag == "option" and self.select and a.get("value"):
            self.assets.append(a["value"])
    def handle_endtag(self, tag):
        if tag == "select":
            self.select = False

def post(path, source, fields, expected=302):
    token = Form(get(source)).token
    assert token, "Missing antiforgery token"
    status, headers, body = request(path, {**fields, "__RequestVerificationToken": token})
    assert status == expected, (path, status, body[:500])
    return headers.get("Location"), body

def enum(value, number, name):
    assert str(value).lower() in (str(number), name.lower()), (value, name)

def record(id, status, name):
    r = api("maintenance/" + id)
    enum(r["status"], status, name)
    return r

def asset(id, status, name, condition=None):
    r = api("assets/" + id)
    enum(r["status"], status, name)
    if condition:
        enum(r["condition"], *condition)
    return r

class FinancialTable(HTMLParser):
    """Read only the financial table, not navigation or other page text."""
    def __init__(self, html):
        super().__init__()
        self.rows = {}
        self.in_body = False
        self.cell = None
        self.row = []
        self.feed(html)

    def handle_starttag(self, tag, attrs):
        if tag == "tbody":
            self.in_body = True
        if self.in_body and tag == "tr":
            self.row = []
        if self.in_body and tag in ("th", "td"):
            self.cell = ""

    def handle_data(self, data):
        if self.cell is not None:
            self.cell += data

    def handle_endtag(self, tag):
        if self.in_body and tag in ("th", "td") and self.cell is not None:
            self.row.append(self.cell.strip())
            self.cell = None
        if self.in_body and tag == "tr":
            assert len(self.row) == 6, self.row
            currency = self.row[0]
            assert currency not in self.rows, currency
            self.rows[currency] = tuple(Decimal(v.replace(",", "")) for v in self.row[1:])
        if tag == "tbody":
            self.in_body = False


def financial():
    html = get("/reports/financial")
    assert "Financial summary by currency" in html
    assert "not accounting depreciation" in html
    rows = FinancialTable(html).rows
    assert rows, "Expected seeded financial rows"
    for currency, (count, purchase, current, change, maintenance) in rows.items():
        assert count > 0 and count == int(count), currency
        assert change == current - purchase, currency
        assert maintenance >= 0, currency
    return rows


def main():
    env = json.loads(get("/verification/environment"))
    assert env == {"mode": "http-verification", "database": "asset_management_test"}, env
    form = Form(get("/maintenance/create"))
    assert form.assets, "Seed eligible assets in the disposable test database first"
    aid = form.assets[0]
    initial_asset = asset(aid, 1, "Available")
    currency = initial_asset["currency"]
    before = financial()
    assert currency in before, currency
    fields = dict(AssetId=aid, Title="MVC lifecycle verification", Type="1",
                  ScheduledAt=(datetime.datetime.now(datetime.timezone.utc) +
                               datetime.timedelta(hours=2)).strftime("%Y-%m-%dT%H:%M"),
                  ServiceProvider="Test fixture", Notes="Initial notes")
    def schedule():
        location, _ = post("/maintenance/create", "/maintenance/create", fields)
        assert location and re.fullmatch(r"/maintenance/[0-9a-fA-F-]{36}", location), location
        return location.rsplit("/", 1)[1]
    def transition(id, action, fields=None):
        path = "/maintenance/" + id
        location, _ = post(path + "/" + action, path, fields or {})
        assert location == path, location
        return get(path)
    id = schedule()
    record(id, 1, "Scheduled")
    asset(aid, 1, "Available")
    post("/maintenance/create", "/maintenance/create", fields, 200)
    record(id, 1, "Scheduled")
    transition(id, "complete", {"Cost":"10.00", "Condition":"3"})
    record(id, 1, "Scheduled")
    transition(id, "start")
    r = record(id, 2, "InProgress")
    assert r["startedAt"]
    asset(aid, 3, "UnderMaintenance")
    transition(id, "start")
    assert record(id, 2, "InProgress")["startedAt"] == r["startedAt"]
    for cost in ("-1", "1.001"):
        transition(id, "complete", {"Cost":cost, "Condition":"3"})
        record(id, 2, "InProgress")
        asset(aid, 3, "UnderMaintenance")
    transition(id, "complete", {"Cost":"123.45", "Condition":"3", "Notes":"Completed test"})
    r = record(id, 3, "Completed")
    assert r["completedAt"] and r["cost"] == 123.45 and r["notes"] == "Completed test"
    asset(aid, 1, "Available", (3, "Good"))
    # Terminal details intentionally have no forms. Obtain a valid token
    # from the scheduling page in the same cookie session to test the server guard.
    path = "/maintenance/" + id
    assert Form(get(path)).token is None, "Closed record exposes a form"
    location, _ = post(path + "/cancel", "/maintenance/create", {})
    assert location == path, location
    assert record(id, 3, "Completed") == r
    id = schedule()
    transition(id, "cancel")
    record(id, 4, "Cancelled")
    asset(aid, 1, "Available", (3, "Good"))
    id = schedule()
    transition(id, "start")
    transition(id, "cancel")
    record(id, 4, "Cancelled")
    asset(aid, 1, "Available", (5, "Poor"))
    after = financial()
    assert before.keys() == after.keys()
    for code, values in before.items():
        expected = (*values[:4], values[4] + (Decimal("123.45") if code == currency else Decimal(0)))
        assert after[code] == expected, (code, expected, after[code])
    assert 'href="/reports/financial"' in get("/maintenance")
    print("PASS: financial valuation arithmetic, currency isolation, completed-only cost delta and navigation")
    print("PASS: isolated MVC scheduling, duplicate rejection, invalid transitions, completion and cancellation")

if __name__ == "__main__":
    main()
