FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore tests/AuthGateway.Bff.PostgreSql.Worker/AuthGateway.Bff.PostgreSql.Worker.csproj --locked-mode
RUN dotnet publish tests/AuthGateway.Bff.PostgreSql.Worker/AuthGateway.Bff.PostgreSql.Worker.csproj \
    --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /var/lib/authgateway/keyring /var/lib/authgateway/certificates \
    && chown -R $APP_UID:$APP_UID /var/lib/authgateway
USER $APP_UID
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AuthGateway.Bff.PostgreSql.Worker.dll"]
