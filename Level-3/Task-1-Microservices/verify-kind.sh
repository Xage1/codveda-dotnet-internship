#!/usr/bin/env bash
set -euo pipefail
cluster=codveda-ci
namespace=codveda-microservices
context=kind-$cluster
k() { kubectl --context "$context" -n "$namespace" "$@"; }
kind create cluster --name "$cluster" --wait 180s
for svc in Catalog Orders Notifications Gateway; do
  image=$(echo "$svc" | tr '[:upper:]' '[:lower:]')
  docker build --build-arg SERVICE="$svc" -t "codveda/$image:lab" .
  kind load docker-image "codveda/$image:lab" --name "$cluster"
done
docker pull rabbitmq:4
kind load docker-image rabbitmq:4 --name "$cluster"
kubectl --context "$context" create namespace "$namespace"
password=$(openssl rand -hex 24)
echo "::add-mask::$password"
k create secret generic broker-credentials --from-literal=password="$password"
k apply -f k8s/lab.yaml
k wait --for=condition=Available deployment --all --timeout=240s
k port-forward --address 127.0.0.1 svc/gateway 5088:8080 >/tmp/codveda-kind-forward.log 2>&1 &
forward=$!
trap 'kill "$forward" 2>/dev/null || true' EXIT
base=http://127.0.0.1:5088
curl --fail --retry 30 --retry-all-errors --retry-delay 2 --max-time 8 "$base/api/products/1" | jq -e '.id == 1 and .price == 1250'
# Verify Kubernetes service DNS and retained queue delivery to a freshly started consumer.
k scale deployment/notifications --replicas=0
k wait --for=delete pod -l app=notifications --timeout=120s
order=$(curl --fail --max-time 12 -H 'Content-Type: application/json' -d '{"productId":1,"quantity":3}' "$base/api/orders")
echo "$order" | jq -e '.productId == 1 and .quantity == 3 and .total == 3750'
id=$(echo "$order" | jq -er '.id')
curl --fail --max-time 8 "$base/api/orders/$id" | jq -e --arg id "$id" '.id == $id and .total == 3750'
k scale deployment/notifications --replicas=1
k rollout status deployment/notifications --timeout=180s
curl --fail --retry 30 --retry-all-errors --retry-delay 2 --max-time 8 "$base/api/notifications/$id" | jq -e --arg id "$id" '.id == $id and .total == 3750'
echo "PASS Kubernetes DNS, gateway routing, order creation and queued notification delivery"
