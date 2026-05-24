# ── Stage 0: Build React frontend ──────────────────────────────
FROM node:20-alpine AS frontend-build
WORKDIR /frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ .
# build:docker outputs to ./dist (not the wwwroot path used by local `npm run build`)
RUN npm run build:docker
# output: /frontend/dist

# ── Stage 1: Runtime base ───────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# ── Stage 2: Build .NET ─────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/DocIntelligence.API/DocIntelligence.API.csproj", "src/DocIntelligence.API/"]
COPY ["src/DocIntelligence.Application/DocIntelligence.Application.csproj", "src/DocIntelligence.Application/"]
COPY ["src/DocIntelligence.Domain/DocIntelligence.Domain.csproj", "src/DocIntelligence.Domain/"]
COPY ["src/DocIntelligence.Infrastructure/DocIntelligence.Infrastructure.csproj", "src/DocIntelligence.Infrastructure/"]
RUN dotnet restore "src/DocIntelligence.API/DocIntelligence.API.csproj"
COPY . .
# Inject the React build output as wwwroot before the .NET build bakes it in
COPY --from=frontend-build /frontend/dist ./src/DocIntelligence.API/wwwroot/
RUN dotnet build "src/DocIntelligence.API/DocIntelligence.API.csproj" -c Release -o /app/build

# ── Stage 3: Publish ────────────────────────────────────────────
FROM build AS publish
RUN dotnet publish "src/DocIntelligence.API/DocIntelligence.API.csproj" -c Release -o /app/publish

# ── Stage 4: Final runtime image ────────────────────────────────
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DocIntelligence.API.dll"]
