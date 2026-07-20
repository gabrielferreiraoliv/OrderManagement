# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution + project files first to maximize layer caching on restore.
COPY OrderManagement.slnx ./
COPY src/ src/
COPY tests/ tests/

RUN dotnet restore OrderManagement.slnx
RUN dotnet publish src/OrderManagement.Api/OrderManagement.Api.csproj \
    -c Release -o /app/publish --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Writable directory for the SQLite database (mounted as a volume in compose).
USER root
RUN mkdir -p /data && chown -R $APP_UID:$APP_UID /data
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrderManagement.Api.dll"]
