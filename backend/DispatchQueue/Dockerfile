FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
USER root
RUN mkdir -p /data && chown "$APP_UID:$APP_UID" /data
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY DispatchQueue.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish DispatchQueue.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "DispatchQueue.dll"]
