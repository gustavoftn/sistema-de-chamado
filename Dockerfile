# 1. Monta a tela
FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

# 2. Compila a API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY api/HelpDesk.Api.csproj api/
RUN dotnet restore api/HelpDesk.Api.csproj
COPY api/ api/
RUN dotnet publish api/HelpDesk.Api.csproj -c Release --no-restore -o /saida

# 3. Imagem final: a API também entrega a tela
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /saida ./
COPY --from=web /web/dist ./wwwroot
RUN mkdir /dados && chown $APP_UID /dados
ENV ConnectionStrings__Banco="Data Source=/dados/helpdesk.db"
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HelpDesk.Api.dll"]
