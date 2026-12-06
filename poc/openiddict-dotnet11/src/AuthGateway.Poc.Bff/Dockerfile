FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY AuthGateway.Poc.Bff.csproj ./
COPY Client/AuthGateway.Poc.Blazor.csproj ./Client/
RUN dotnet restore AuthGateway.Poc.Bff.csproj

COPY . ./
RUN dotnet publish AuthGateway.Poc.Bff.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish ./
ENTRYPOINT ["dotnet", "AuthGateway.Poc.Bff.dll"]
