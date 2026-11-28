FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Contracts/AegisPay.BuildingBlocks.Contracts.csproj", "src/BuildingBlocks/Contracts/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Notification/AegisPay.Notification.Domain/AegisPay.Notification.Domain.csproj", "src/Services/Notification/AegisPay.Notification.Domain/"]
COPY ["src/Services/Notification/AegisPay.Notification.Application/AegisPay.Notification.Application.csproj", "src/Services/Notification/AegisPay.Notification.Application/"]
COPY ["src/Services/Notification/AegisPay.Notification.Infrastructure/AegisPay.Notification.Infrastructure.csproj", "src/Services/Notification/AegisPay.Notification.Infrastructure/"]
COPY ["src/Services/Notification/AegisPay.Notification.API/AegisPay.Notification.API.csproj", "src/Services/Notification/AegisPay.Notification.API/"]
RUN dotnet restore "src/Services/Notification/AegisPay.Notification.API/AegisPay.Notification.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Notification/", "src/Services/Notification/"]
RUN dotnet publish "src/Services/Notification/AegisPay.Notification.API/AegisPay.Notification.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Notification.API.dll"]
