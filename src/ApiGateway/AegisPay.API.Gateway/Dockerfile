FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/ApiGateway/AegisPay.API.Gateway/AegisPay.API.Gateway.csproj", "src/ApiGateway/AegisPay.API.Gateway/"]
RUN dotnet restore "src/ApiGateway/AegisPay.API.Gateway/AegisPay.API.Gateway.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/ApiGateway/AegisPay.API.Gateway/", "src/ApiGateway/AegisPay.API.Gateway/"]
RUN dotnet publish "src/ApiGateway/AegisPay.API.Gateway/AegisPay.API.Gateway.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.API.Gateway.dll"]
