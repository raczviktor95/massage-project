# ASP.NET Core 8 backend Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["MassageProject.Api.csproj", "./"]
RUN dotnet restore "MassageProject.Api.csproj"

COPY . .
RUN dotnet publish "MassageProject.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MassageProject.Api.dll"]
