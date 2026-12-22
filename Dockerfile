# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/EduHub.MiniApi.csproj src/
RUN dotnet restore src/EduHub.MiniApi.csproj

COPY src/ src/
RUN dotnet publish src/EduHub.MiniApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]