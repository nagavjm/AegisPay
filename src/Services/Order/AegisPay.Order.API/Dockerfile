FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Contracts/AegisPay.BuildingBlocks.Contracts.csproj", "src/BuildingBlocks/Contracts/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Order/AegisPay.Order.Domain/AegisPay.Order.Domain.csproj", "src/Services/Order/AegisPay.Order.Domain/"]
COPY ["src/Services/Order/AegisPay.Order.Application/AegisPay.Order.Application.csproj", "src/Services/Order/AegisPay.Order.Application/"]
COPY ["src/Services/Order/AegisPay.Order.Infrastructure/AegisPay.Order.Infrastructure.csproj", "src/Services/Order/AegisPay.Order.Infrastructure/"]
COPY ["src/Services/Order/AegisPay.Order.API/AegisPay.Order.API.csproj", "src/Services/Order/AegisPay.Order.API/"]
RUN dotnet restore "src/Services/Order/AegisPay.Order.API/AegisPay.Order.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Order/", "src/Services/Order/"]
RUN dotnet publish "src/Services/Order/AegisPay.Order.API/AegisPay.Order.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Order.API.dll"]
