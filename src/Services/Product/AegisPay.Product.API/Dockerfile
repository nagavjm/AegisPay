FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Product/AegisPay.Product.Domain/AegisPay.Product.Domain.csproj", "src/Services/Product/AegisPay.Product.Domain/"]
COPY ["src/Services/Product/AegisPay.Product.Application/AegisPay.Product.Application.csproj", "src/Services/Product/AegisPay.Product.Application/"]
COPY ["src/Services/Product/AegisPay.Product.Infrastructure/AegisPay.Product.Infrastructure.csproj", "src/Services/Product/AegisPay.Product.Infrastructure/"]
COPY ["src/Services/Product/AegisPay.Product.API/AegisPay.Product.API.csproj", "src/Services/Product/AegisPay.Product.API/"]
RUN dotnet restore "src/Services/Product/AegisPay.Product.API/AegisPay.Product.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Product/", "src/Services/Product/"]
RUN dotnet publish "src/Services/Product/AegisPay.Product.API/AegisPay.Product.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Product.API.dll"]
