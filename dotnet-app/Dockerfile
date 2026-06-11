# syntax=docker/dockerfile:1

# ---- build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (better layer caching) using only the project file.
COPY src/DotnetApp/DotnetApp.csproj src/DotnetApp/
RUN dotnet restore src/DotnetApp/DotnetApp.csproj

# Copy the rest of the web app and publish.
COPY src/DotnetApp/ src/DotnetApp/
RUN dotnet publish src/DotnetApp/DotnetApp.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---- runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as the non-root user shipped in the aspnet image.
USER app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "DotnetApp.dll"]
