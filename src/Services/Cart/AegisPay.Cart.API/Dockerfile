FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/BuildingBlocks/Abstractions/AegisPay.BuildingBlocks.Abstractions.csproj", "src/BuildingBlocks/Abstractions/"]
COPY ["src/BuildingBlocks/Contracts/AegisPay.BuildingBlocks.Contracts.csproj", "src/BuildingBlocks/Contracts/"]
COPY ["src/BuildingBlocks/Observability/AegisPay.BuildingBlocks.Observability.csproj", "src/BuildingBlocks/Observability/"]
COPY ["src/BuildingBlocks/Security/AegisPay.BuildingBlocks.Security.csproj", "src/BuildingBlocks/Security/"]
COPY ["src/Services/Cart/AegisPay.Cart.Domain/AegisPay.Cart.Domain.csproj", "src/Services/Cart/AegisPay.Cart.Domain/"]
COPY ["src/Services/Cart/AegisPay.Cart.Application/AegisPay.Cart.Application.csproj", "src/Services/Cart/AegisPay.Cart.Application/"]
COPY ["src/Services/Cart/AegisPay.Cart.Infrastructure/AegisPay.Cart.Infrastructure.csproj", "src/Services/Cart/AegisPay.Cart.Infrastructure/"]
COPY ["src/Services/Cart/AegisPay.Cart.API/AegisPay.Cart.API.csproj", "src/Services/Cart/AegisPay.Cart.API/"]
RUN dotnet restore "src/Services/Cart/AegisPay.Cart.API/AegisPay.Cart.API.csproj"

COPY ["src/BuildingBlocks/", "src/BuildingBlocks/"]
COPY ["src/Services/Cart/", "src/Services/Cart/"]
RUN dotnet publish "src/Services/Cart/AegisPay.Cart.API/AegisPay.Cart.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AegisPay.Cart.API.dll"]
