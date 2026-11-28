FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Contracts/AegisPay.BuildingBlocks.Contracts.csproj", "src/BuildingBlocks/Contracts/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Payment/AegisPay.Payment.Domain/AegisPay.Payment.Domain.csproj", "src/Services/Payment/AegisPay.Payment.Domain/"]
COPY ["src/Services/Payment/AegisPay.Payment.Application/AegisPay.Payment.Application.csproj", "src/Services/Payment/AegisPay.Payment.Application/"]
COPY ["src/Services/Payment/AegisPay.Payment.Infrastructure/AegisPay.Payment.Infrastructure.csproj", "src/Services/Payment/AegisPay.Payment.Infrastructure/"]
COPY ["src/Services/Payment/AegisPay.Payment.API/AegisPay.Payment.API.csproj", "src/Services/Payment/AegisPay.Payment.API/"]
RUN dotnet restore "src/Services/Payment/AegisPay.Payment.API/AegisPay.Payment.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Payment/", "src/Services/Payment/"]
RUN dotnet publish "src/Services/Payment/AegisPay.Payment.API/AegisPay.Payment.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Payment.API.dll"]
