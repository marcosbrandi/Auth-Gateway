FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props AuthGateway.slnx ./
COPY src/AuthGateway.Domain/ src/AuthGateway.Domain/
COPY src/AuthGateway.Infrastructure/ src/AuthGateway.Infrastructure/
COPY src/AuthGateway.Issuer/ src/AuthGateway.Issuer/
RUN dotnet publish src/AuthGateway.Issuer/AuthGateway.Issuer.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AuthGateway.Issuer.dll"]
