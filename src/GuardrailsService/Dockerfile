# ── Build stage ────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY GuardrailsService.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app/publish

# ── Runtime stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Port matches the Python guardrails_service (port 8003)
#EXPOSE 8003
#ENV ASPNETCORE_URLS=http://+:8003

ENTRYPOINT ["dotnet", "GuardrailsService.dll"]
