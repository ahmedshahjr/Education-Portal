FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Install Node.js 22 LTS for Angular 22 production build
# Node.js 22 LTS (22.24.0, meets AGENTS.md 22.22.3+), from nodejs.org with a pinned SHA256
ARG NODE_VERSION=22.24.0
ARG NODE_SHA256=d97f6cf3dcda8aac8401ffc168b0e6b6debb387a10816752e40e4bc88de33fa2
RUN apt-get update && apt-get install -y --no-install-recommends curl ca-certificates xz-utils \
    && rm -rf /var/lib/apt/lists/* \
    && curl -fsSLo /tmp/node.tar.xz "https://nodejs.org/dist/v${NODE_VERSION}/node-v${NODE_VERSION}-linux-x64.tar.xz" \
    && echo "${NODE_SHA256}  /tmp/node.tar.xz" | sha256sum -c - \
    && tar -xJf /tmp/node.tar.xz -C /usr/local --strip-components=1 --no-same-owner \
    && rm /tmp/node.tar.xz \
    && node --version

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
# PDFs (EDP-114): SkiaSharp (report cards) cannot load without libfontconfig1, and PdfSharpCore (receipts, rosters, letters)
# needs an installed font: DejaVu Sans, named in FeePdfLayout. The Arabic and Urdu report card fonts are embedded in the app.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 libfontconfig1 fonts-dejavu-core curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build --chown=app:app /app/publish ./
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "EducationPortal.Web.dll"]
