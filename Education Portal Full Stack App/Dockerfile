FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Install Node.js 22 LTS for Angular 22 production build
RUN apt-get update && apt-get install -y --no-install-recommends curl ca-certificates gnupg \
    && curl -fsSL https://deb.nodesource.com/setup_22.x | bash - \
    && apt-get install -y --no-install-recommends nodejs \
    && rm -rf /var/lib/apt/lists/*

COPY . /src/

ENV NODE_OPTIONS="--max-old-space-size=3072"
RUN dotnet restore "src/Web/Web.csproj" -p:NuGetAudit=false
RUN dotnet publish "src/Web/Web.csproj" -c Release -o /app/publish --no-restore -p:NuGetAudit=false

# Generate idempotent EF Core SQL migration script from already-built Release assemblies
RUN dotnet tool install --global dotnet-ef --version 10.* || dotnet tool install --global dotnet-ef
ENV PATH="${PATH}:/root/.dotnet/tools"
RUN dotnet ef migrations script \
    --idempotent \
    --no-build \
    --configuration Release \
    --project "src/Infrastructure/Infrastructure.csproj" \
    --startup-project "src/Web/Web.csproj" \
    --output /app/publish/migrations.sql

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build --chown=app:app /app/publish ./
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "EducationPortal.Web.dll"]
