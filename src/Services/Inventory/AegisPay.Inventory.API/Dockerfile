FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Contracts/AegisPay.BuildingBlocks.Contracts.csproj", "src/BuildingBlocks/Contracts/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Inventory/AegisPay.Inventory.Domain/AegisPay.Inventory.Domain.csproj", "src/Services/Inventory/AegisPay.Inventory.Domain/"]
COPY ["src/Services/Inventory/AegisPay.Inventory.Application/AegisPay.Inventory.Application.csproj", "src/Services/Inventory/AegisPay.Inventory.Application/"]
COPY ["src/Services/Inventory/AegisPay.Inventory.Infrastructure/AegisPay.Inventory.Infrastructure.csproj", "src/Services/Inventory/AegisPay.Inventory.Infrastructure/"]
COPY ["src/Services/Inventory/AegisPay.Inventory.API/AegisPay.Inventory.API.csproj", "src/Services/Inventory/AegisPay.Inventory.API/"]
RUN dotnet restore "src/Services/Inventory/AegisPay.Inventory.API/AegisPay.Inventory.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Inventory/", "src/Services/Inventory/"]
RUN dotnet publish "src/Services/Inventory/AegisPay.Inventory.API/AegisPay.Inventory.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Inventory.API.dll"]
