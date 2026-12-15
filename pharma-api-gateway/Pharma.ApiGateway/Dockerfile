FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8082

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["nuget.config", "."]
COPY ["Pharma.ApiGateway/Pharma.ApiGateway.csproj", "Pharma.ApiGateway/"]
RUN dotnet restore "Pharma.ApiGateway/Pharma.ApiGateway.csproj"

COPY . .
WORKDIR "/src/Pharma.ApiGateway"
RUN dotnet build "./Pharma.ApiGateway.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Pharma.ApiGateway.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Pharma.ApiGateway.dll"]
