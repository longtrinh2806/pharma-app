FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["nuget.config", "./"]
COPY ["Pharma.Document.API/Pharma.Document.API.csproj", "Pharma.Document.API/"]
COPY ["Pharma.Document.Application/Pharma.Document.Application.csproj", "Pharma.Document.Application/"]
COPY ["Pharma.Document.Domain/Pharma.Document.Domain.csproj", "Pharma.Document.Domain/"]
COPY ["Pharma.Document.Infrastructure/Pharma.Document.Infrastructure.csproj", "Pharma.Document.Infrastructure/"]

RUN dotnet restore "Pharma.Document.API/Pharma.Document.API.csproj"

COPY . .
WORKDIR "/src/Pharma.Document.API"
RUN dotnet build "./Pharma.Document.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Pharma.Document.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Pharma.Document.API.dll"]
