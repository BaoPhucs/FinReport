# FinReport.Worker/Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["FinReport.Worker/FinReport.Worker.csproj", "FinReport.Worker/"]
COPY ["FinReport.Core/FinReport.Core.csproj", "FinReport.Core/"]
COPY ["FinReport.Infrastructure/FinReport.Infrastructure.csproj", "FinReport.Infrastructure/"]
RUN dotnet restore "FinReport.Worker/FinReport.Worker.csproj"

COPY . .
WORKDIR "/src/FinReport.Worker"
RUN dotnet build "FinReport.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "FinReport.Worker.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinReport.Worker.dll"]