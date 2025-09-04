# This tells Docker to use Microsoft's .NET 9 runtime image as the base
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER app
WORKDIR /app
# Expose ports that our app will listen on
EXPOSE 8080
EXPOSE 8081

# This stage is for building the application
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first (for better Docker layer caching)
COPY ["src/ReadCircle.Api/ReadCircle.Api.csproj", "ReadCircle.Api/"]
COPY ["src/ReadCircle.Infrastructure/ReadCircle.Infrastructure.csproj", "ReadCircle.Infrastructure/"]
COPY ["src/ReadCircle.Core/ReadCircle.Core.csproj", "ReadCircle.Core/"]

# Restore NuGet packages
RUN dotnet restore "ReadCircle.Api/ReadCircle.Api.csproj"

# Copy all source code
COPY src/ .
WORKDIR "/src/ReadCircle.Api"

# Build the application
RUN dotnet build "ReadCircle.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage - creates the final deployable version
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ReadCircle.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final stage - creates the actual container we'll run
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# This tells Docker how to start our application
ENTRYPOINT ["dotnet", "ReadCircle.Api.dll"]