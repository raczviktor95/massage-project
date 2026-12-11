# ASP.NET Core 8 backend Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
ARG APP_RELEASE=development

COPY ["MassageProject.Api.csproj", "./"]
RUN dotnet restore "MassageProject.Api.csproj"

COPY . .
RUN dotnet publish "MassageProject.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false /p:InformationalVersion=$APP_RELEASE

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS final
RUN apk upgrade --no-cache && apk add --no-cache icu-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "MassageProject.Api.dll"]
