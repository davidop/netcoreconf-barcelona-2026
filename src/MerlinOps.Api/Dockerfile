# MerlinOps API container for the live demo (Azure Container Apps).
# Build context: repository root, because the policy file lives in policies/.
#   docker build -f src/MerlinOps.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY policies/ policies/
COPY src/MerlinOps.Api/ src/MerlinOps.Api/
RUN dotnet publish src/MerlinOps.Api/MerlinOps.Api.csproj -c Release -o /app --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app ./
# The base image runs as the non-root "app" user, which cannot write to /app:
# keep the SQLite run store and the local rollback sandbox under /tmp.
ENV MERLINOPS_URL=http://+:8080 \
    MERLINOPS_DB=/tmp/merlinops.db \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "MerlinOps.Api.dll"]
