#!/usr/bin/env bash
set -euo pipefail
base=http://127.0.0.1:5088
tmp=$(mktemp)
trap 'rm -f "$tmp"' EXIT
status() { curl -sS --max-time 12 -o "$tmp" -w '%{http_code}' "$@"; }
expect() {
  local want=$1; shift
  local actual
  actual=$(status "$@")
  if [[ "$actual" != "$want" ]]; then cat "$tmp" >&2; echo "Expected $want, got $actual" >&2; return 1; fi
}
curl --fail --retry 30 --retry-all-errors --retry-delay 2 --max-time 8 "$base/api/products/1" | jq -e '.id == 1 and .price == 1250'
expect 200 "$base/health"
# The gateway may start before Orders; wait for a genuine Orders 404.
for attempt in {1..30}; do
  if [[ "$(status "$base/api/orders/00000000-0000-0000-0000-000000000000" || true)" == 404 ]]; then break; fi
  sleep 2
done
expect 404 "$base/api/orders/00000000-0000-0000-0000-000000000000"
expect 404 "$base/api/products/999"
expect 400 -H 'Content-Type: application/json' -d '{"productId":1,"quantity":0}' "$base/api/orders"
expect 404 -H 'Content-Type: application/json' -d '{"productId":999,"quantity":2}' "$base/api/orders"
# Pause only the consumer to prove delivery is asynchronous and queued in the broker.
docker compose stop notifications
expect 201 -H 'Content-Type: application/json' -d '{"productId":1,"quantity":2}' "$base/api/orders"
jq -e '.productId == 1 and .quantity == 2 and .total == 2500' "$tmp"
id=$(jq -er '.id' "$tmp")
expect 200 "$base/api/orders/$id"
jq -e --arg id "$id" '.id == $id and .total == 2500' "$tmp"
docker compose start notifications
curl --fail --retry 30 --retry-all-errors --retry-delay 2 --max-time 8 "$base/api/notifications/$id" | jq -e --arg id "$id" '.id == $id and .total == 2500'
expect 404 "$base/api/orders/00000000-0000-0000-0000-000000000000"
docker compose stop broker
expect 503 -H 'Content-Type: application/json' -d '{"productId":1,"quantity":2}' "$base/api/orders"
docker compose stop catalog
expect 503 "$base/api/products/1"
expect 503 -H 'Content-Type: application/json' -d '{"productId":1,"quantity":2}' "$base/api/orders"
docker compose stop orders
expect 503 "$base/api/orders/$id"
echo 'Catalog, order, broker delivery and outage checks passed.'
