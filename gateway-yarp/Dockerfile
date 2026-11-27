FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SmartClaims.Gateway/SmartClaims.Gateway.csproj SmartClaims.Gateway/
RUN dotnet restore SmartClaims.Gateway/SmartClaims.Gateway.csproj
COPY SmartClaims.Gateway/ SmartClaims.Gateway/
RUN dotnet publish SmartClaims.Gateway/SmartClaims.Gateway.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "SmartClaims.Gateway.dll"]
