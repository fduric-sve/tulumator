# One image, one service: the ASP.NET Core server plus the built frontend and the content folder.

FROM node:24-alpine AS web
WORKDIR /src/web
COPY web/package*.json ./
RUN npm ci
COPY web/ ./
# Vite writes to ../server/wwwroot (see web/vite.config.ts).
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY server/ server/
COPY --from=web /src/server/wwwroot server/wwwroot
RUN dotnet publish server -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY content/ content/
ENV ContentPath=/app/content
# The aspnet image listens on 8080 by default.
EXPOSE 8080
ENTRYPOINT ["dotnet", "server.dll"]
