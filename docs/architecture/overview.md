# AegisPay Architecture Overview

## Target Stack
- **Backend:** .NET 9 (`net9.0`), ASP.NET Core, EF Core, Dapper, MediatR, FluentValidation
- **API Gateway:** Ocelot (`AegisPay.API.Gateway`)
- **Frontend:** Angular 18 (`aegispay-web`)
- **Messaging:** Azure Service Bus Standard (Topics, Subscriptions, Peek-Lock, DLQ)
- **Database:** SQL Server / Azure SQL Database (Database-per-Microservice)
- **Container Orchestration:** Azure Kubernetes Service (AKS) + Kubernetes Gateway API + Helm

## Microservices & Boundaries
1. **Order Service** (`AegisPay.Order.*`) — Order lifecycle, validation, Saga coordination.
2. **Payment Service** (`AegisPay.Payment.*`) — Payments, refunds, idempotency, resilience.
3. **Inventory Service** (`AegisPay.Inventory.*`) — Stock levels, reservations, optimistic concurrency (`rowversion`).
4. **Notification Service** (`AegisPay.Notification.*`) — Async Email/SMS notifications, retries, DLQ handling.
5. **API Gateway** (`AegisPay.API.Gateway`) — Single external API entry point via Ocelot.
