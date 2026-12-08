# syntax=docker/dockerfile:1

# Build context is the backend/ folder:  docker build -t shop-api backend

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project files first so the restore layer is cached until a package changes.
COPY Directory.Build.props ./
COPY src/Api/Shop.Api.csproj src/Api/
COPY src/Application/Shop.Application.csproj src/Application/
COPY src/Domain/Shop.Domain.csproj src/Domain/
COPY src/Infrastructure/Shop.Infrastructure.csproj src/Infrastructure/
RUN dotnet restore src/Api/Shop.Api.csproj

COPY src ./src
RUN dotnet publish src/Api/Shop.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false


# Target "migrate": a one-shot image that applies the EF Core migrations and exits.
# Run it as an explicit deployment step; the API never migrates at startup.
FROM build AS migrations-build
RUN dotnet tool install dotnet-ef --version 10.0.15 --tool-path /tools
RUN arch="$(uname -m)"; rid=linux-x64; [ "$arch" = "aarch64" ] && rid=linux-arm64; \
    /tools/dotnet-ef migrations bundle \
      --project src/Infrastructure --startup-project src/Api \
      --self-contained -r "$rid" --output /out/efbundle --force

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrate
WORKDIR /migrate
COPY --from=migrations-build /out/efbundle ./efbundle
USER $APP_UID
# The connection string comes from the environment, like the API's.
ENTRYPOINT ["sh", "-c", "exec ./efbundle --connection \"$ConnectionStrings__Default\""]


# Default target: the API.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# curl is only here for the container health check.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

# Uploaded product images live here. Mount a persistent volume on this path.
RUN mkdir -p /app/uploads && chown $APP_UID /app/uploads
VOLUME /app/uploads

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    Storage__RootPath=/app/uploads

USER $APP_UID
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
  CMD curl --fail --silent http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Shop.Api.dll"]
