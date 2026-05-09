# FinReport.API/Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# Copy file csproj và restore trước để tận dụng cache
COPY ["FinReport.API/FinReport.API.csproj", "FinReport.API/"]
COPY ["FinReport.Core/FinReport.Core.csproj", "FinReport.Core/"]
COPY ["FinReport.Infrastructure/FinReport.Infrastructure.csproj", "FinReport.Infrastructure/"]
RUN dotnet restore "FinReport.API/FinReport.API.csproj"

# Copy toàn bộ source code còn lại
COPY . .
WORKDIR "/src/FinReport.API"
RUN dotnet build "FinReport.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "FinReport.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinReport.API.dll"]