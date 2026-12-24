# Stage 1: build & publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj first for better Docker layer caching
COPY src/EduHub.Api/EduHub.Api.csproj src/EduHub.Api/
RUN dotnet restore src/EduHub.Api/EduHub.Api.csproj

# Copy source and publish
COPY src/EduHub.Api/ src/EduHub.Api/
RUN dotnet publish src/EduHub.Api/EduHub.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Non-root user for security (built into .NET 8/9/10 images)
USER $APP_UID

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV LogFile__Path=""

EXPOSE 8080

ENTRYPOINT ["dotnet", "EduHub.Api.dll"]