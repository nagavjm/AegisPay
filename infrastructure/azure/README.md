# Azure Infrastructure Provisioning (Free/Dev Cost-Optimized)

## 1. Create Resource Group, ACR, and AKS (Free Tier, 1x Standard_B2s)
```bash
az group create --name rg-aegispay-dev --location centralindia
az acr create --resource-group rg-aegispay-dev --name acraegispaydev --sku Basic
az aks create \
  --resource-group rg-aegispay-dev \
  --name aks-aegispay-dev \
  --tier free \
  --node-count 1 \
  --node-vm-size Standard_B2s \
  --enable-oidc-issuer \
  --enable-workload-identity \
  --attach-acr acraegispaydev \
  --generate-ssh-keys
```

## 2. Stop / Cleanup to Save Azure Credits
```bash
# Pause AKS compute billing when idle
az aks stop --resource-group rg-aegispay-dev --name aks-aegispay-dev

# Full cleanup
az group delete --name rg-aegispay-dev --yes --no-wait
```
