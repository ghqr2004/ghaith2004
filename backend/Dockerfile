# ============================================================================
# CyberPortal ASP.NET Core 8 Web API — Multi-Stage Production Dockerfile
# Compatible with Render.com, Railway, and Fly.io
# ============================================================================

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy build props & project files first for fast Docker layer caching
COPY Directory.Build.props Directory.Packages.props CyberPortal.sln ./
COPY src/CyberPortal.Domain/CyberPortal.Domain.csproj src/CyberPortal.Domain/
COPY src/CyberPortal.Application/CyberPortal.Application.csproj src/CyberPortal.Application/
COPY src/CyberPortal.Infrastructure/CyberPortal.Infrastructure.csproj src/CyberPortal.Infrastructure/
COPY src/CyberPortal.Api/CyberPortal.Api.csproj src/CyberPortal.Api/

RUN dotnet restore src/CyberPortal.Api/CyberPortal.Api.csproj

# Copy full backend source and publish Release build
COPY src/ src/
RUN dotnet publish src/CyberPortal.Api/CyberPortal.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Runtime stage (small, non-root)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
EXPOSE 8080

# Bind dynamically to $PORT (Render/Railway inject PORT automatically)
USER $APP_UID
ENTRYPOINT ["dotnet", "CyberPortal.Api.dll"]
