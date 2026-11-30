# MyEngine Games back end (ASP.NET API + the built React site) as one container.
# Build context = the Website/ folder:   docker build -t myengine-games Website
#
# Used by render.yaml (repo root). Any Docker host works the same way: run it
# with a persistent volume at /var/data, or uploads and the SQLite database
# disappear on every redeploy.

# 1) Build the React client (vite writes it into Server/wwwroot).
FROM node:24-alpine AS client
WORKDIR /src/Client
COPY Client/package.json Client/package-lock.json ./
RUN npm ci
COPY Client/ ./
RUN npm run build

# 2) Publish the server, with the client's output in wwwroot.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY Server/Server.csproj Server/
RUN dotnet restore Server/Server.csproj
COPY Server/ Server/
COPY --from=client /src/Server/wwwroot Server/wwwroot
RUN dotnet publish Server/Server.csproj -c Release -o /app --no-restore

# 3) Small runtime image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=server /app ./
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://0.0.0.0:8080 \
    Site__DataPath=/var/data
EXPOSE 8080
ENTRYPOINT ["dotnet", "Server.dll"]
