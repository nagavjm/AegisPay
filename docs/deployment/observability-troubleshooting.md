# Observability & AKS Troubleshooting Runbook

## 1. Distributed Tracing (OpenTelemetry)
- All services register `AddOpenTelemetry()` via `AddAegisPayObservability(serviceName)`.
- Health check paths (`/health/*`) are excluded from trace sampling to avoid Azure Monitor ingestion noise and cost.
- Set `OTEL_EXPORTER_OTLP_ENDPOINT` in AKS ConfigMap/Secret to export traces and metrics to Azure Monitor / OTel Collector.

## 2. Pod & CrashLoopBackOff Troubleshooting
```bash
kubectl get pods -n aegispay
kubectl describe pod <pod-name> -n aegispay
kubectl logs <pod-name> -n aegispay --previous
```

## 3. Load Testing (k6)
```bash
k6 run -e GATEWAY_URL=http://localhost:8080 scripts/load-test.js
```
