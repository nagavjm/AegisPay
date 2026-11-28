# Helm Operations: Upgrade, Rollback & KEDA Scaling

## Safe Atomic Upgrade (AKS)
```bash
helm upgrade --install aegispay-gateway infrastructure/helm/aegispay-gateway \
  --namespace aegispay \
  -f infrastructure/helm/aegispay-gateway/values-prod.yaml \
  --set image.tag=0.2.0 \
  --atomic \
  --timeout 5m
```

## Check Release History & Rollback
```bash
helm history order-service --namespace aegispay
helm rollback order-service 1 --namespace aegispay
```

## Cost-Controlled Dev Scaling
- In `values-dev.yaml`, `replicaCount: 1`, `autoscaling.enabled: false`, `keda.enabled: false`.
- In `values-prod.yaml`, `HPA`, `KEDA ScaledObject` (Azure Service Bus subscription `messageCount: 10`), and `PodDisruptionBudget` (`minAvailable: 1`) are enabled.
