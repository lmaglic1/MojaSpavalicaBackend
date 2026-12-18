FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MojaSpavalica.csproj nuget.config ./
RUN dotnet restore MojaSpavalica.csproj --configfile nuget.config

COPY . .
RUN dotnet publish MojaSpavalica.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

COPY --from=build /app/publish ./
USER $APP_UID
ENTRYPOINT ["dotnet", "MojaSpavalica.dll"]
