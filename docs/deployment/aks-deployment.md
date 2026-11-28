# AKS Deployment Guide (Cost-Optimized Free/Dev Tier)

## Cost Control Guidelines
- **AKS Tier:** Free control plane tier (`--tier free`).
- **Node Pool:** Single `Standard_B2s` node for dev/learning.
- **Replicas:** Start with 1 replica per service.
- **Stop Cluster When Idle:** `az aks stop --resource-group rg-aegispay-dev --name aks-aegispay-dev`
- **Start Cluster:** `az aks start --resource-group rg-aegispay-dev --name aks-aegispay-dev`

## Namespace & Exposure
- Namespace: `aegispay`
- External access ONLY via Kubernetes Gateway API -> `aegispay-web` (`/`) and `aegispay-gateway` (`/api/*`).
- All microservices use `ClusterIP` only.
