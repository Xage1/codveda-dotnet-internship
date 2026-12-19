# Level 3 Task 1 — Microservices
An isolated .NET 8 lab with Catalog, Orders, Notifications and an API Gateway. Services discover one another by DNS in Compose or Kubernetes. Orders validate products with Catalog over HTTP, compute totals, and publish an OrderCreated event with RabbitMQ publisher confirms. Notifications consumes the queue asynchronously and acknowledges processed messages; receipt lookup makes delivery observable.

## Local Docker Compose
From this directory, set a disposable nonempty broker password (do not commit it):
```powershell
$env:BROKER_PASSWORD = [guid]::NewGuid().ToString("N")
docker compose up --build -d
```
On Bash: `export BROKER_PASSWORD=$(openssl rand -hex 24)` followed by the same Compose command. Only the gateway is exposed on loopback port 5088. Use Postman or any HTTP client.

| Method | URL path | Expected |
|---|---|---|
| GET | /health | 200 |
| GET | /api/products/1 | 200, price 1250 |
| POST | /api/orders | 201 for JSON {"productId":1,"quantity":2}; total 2500 |
| GET | /api/orders/{id} | 200 for returned ID |
| GET | /api/notifications/{id} | Eventually 200 for the asynchronously processed ID |

Run `bash verify-compose.sh` in a disposable environment with Bash, curl and jq. The script stops services deliberately and checks delivery after restarting the notification consumer, invalid inputs and dependency failures. Run `docker compose down --volumes --remove-orphans` afterwards (deletes lab data). GitHub Actions runs these checks automatically with an ephemeral broker password.

## Kubernetes (local kind cluster)
With Docker, kubectl and kind installed, build/load the four application images into an isolated cluster, not your existing production context:
```bash
kind create cluster --name codveda-lab
for svc in Catalog Orders Notifications Gateway; do
  image=$(echo "$svc" | tr '[:upper:]' '[:lower:]')
  docker build --build-arg SERVICE="$svc" -t "codveda/$image:lab" .
  kind load docker-image "codveda/$image:lab" --name codveda-lab
done
kubectl --context kind-codveda-lab create namespace codveda-microservices
kubectl --context kind-codveda-lab -n codveda-microservices create secret generic broker-credentials --from-literal=password="$(openssl rand -hex 24)"
kubectl --context kind-codveda-lab apply -f k8s/lab.yaml
kubectl --context kind-codveda-lab -n codveda-microservices wait --for=condition=Available deployment --all --timeout=180s
kubectl --context kind-codveda-lab -n codveda-microservices port-forward svc/gateway 5088:8080
```
Use the same API paths, including order creation and notification lookup. Clean up with `kind delete cluster --name codveda-lab`. The dedicated CI job runs `bash verify-kind.sh` in a disposable kind cluster and verifies Kubernetes service discovery, order creation and delivery of a queued notification after restarting the consumer. Do not run this script in an existing production cluster. A passing job is required before declaring the cluster deployment verified.

## Deliberate limits
Orders and notification receipts are in-memory and single-replica. Acknowledgements and publisher confirms do not supply end-to-end exactly-once or atomic database/broker transactions. A lost HTTP response or interrupted publish can leave ambiguous results; production requires durable stores, transactional outbox, persistent idempotency keys, retry and dead-letter strategy, TLS and access controls. Broker data uses a Compose volume but Kubernetes uses temporary storage. No production infrastructure is required. Exact original assignment wording remains unverified.
