FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first to leverage Docker cache
COPY ["nuget.config", "./"]
COPY ["Pharma.AiAssistant.API/Pharma.AiAssistant.API.csproj", "Pharma.AiAssistant.API/"]
COPY ["Pharma.AiAssistant.Application/Pharma.AiAssistant.Application.csproj", "Pharma.AiAssistant.Application/"]
COPY ["Pharma.AiAssistant.Domain/Pharma.AiAssistant.Domain.csproj", "Pharma.AiAssistant.Domain/"]
COPY ["Pharma.AiAssistant.Infrastructure/Pharma.AiAssistant.Infrastructure.csproj", "Pharma.AiAssistant.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Pharma.AiAssistant.API/Pharma.AiAssistant.API.csproj"

# Copy the rest of the code
COPY . .
WORKDIR "/src/Pharma.AiAssistant.API"
RUN dotnet build "./Pharma.AiAssistant.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Pharma.AiAssistant.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Pharma.AiAssistant.API.dll"]
