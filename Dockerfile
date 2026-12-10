# Builds one image that contains the Angular app and the ASP.NET Core API.
# Render runs this Dockerfile; the API also serves the Angular files.

# ---------- 1. Build the Angular app ----------
FROM node:22-alpine AS frontend
WORKDIR /src/frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# ---------- 2. Publish the API ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/PlacementTracker.Api/PlacementTracker.Api.csproj backend/PlacementTracker.Api/
RUN dotnet restore backend/PlacementTracker.Api/PlacementTracker.Api.csproj
COPY backend/PlacementTracker.Api/ backend/PlacementTracker.Api/
RUN dotnet publish backend/PlacementTracker.Api/PlacementTracker.Api.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

# ---------- 3. Runtime image ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=backend /app/publish ./
COPY --from=frontend /src/frontend/dist/frontend/browser ./wwwroot

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000

ENTRYPOINT ["dotnet", "PlacementTracker.Api.dll"]
