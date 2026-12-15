FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first to leverage Docker cache
COPY ["nuget.config", "./"]
COPY ["Pharma.Notification.API/Pharma.Notification.API.csproj", "Pharma.Notification.API/"]
COPY ["Pharma.Notification.Application/Pharma.Notification.Application.csproj", "Pharma.Notification.Application/"]
COPY ["Pharma.Notification.Domain/Pharma.Notification.Domain.csproj", "Pharma.Notification.Domain/"]
COPY ["Pharma.Notification.Infrastructure/Pharma.Notification.Infrastructure.csproj", "Pharma.Notification.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Pharma.Notification.API/Pharma.Notification.API.csproj"

# Copy the rest of the code
COPY . .
WORKDIR "/src/Pharma.Notification.API"
RUN dotnet build "./Pharma.Notification.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Pharma.Notification.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Pharma.Notification.API.dll"]
