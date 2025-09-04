FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first to leverage Docker caching
COPY src/ReadCircle.Api/*.csproj ./ReadCircle.Api/
COPY src/ReadCircle.Core/*.csproj ./ReadCircle.Core/
COPY src/ReadCircle.Infrastructure/*.csproj ./ReadCircle.Infrastructure/
COPY *.sln .

# Restore packages
RUN dotnet restore

# Copy the rest of the source code
COPY src/. .

# Publish the application
WORKDIR /src/ReadCircle.Api
RUN dotnet publish -c Release -o /app

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Set non-root user
RUN adduser --disabled-password --gecos "" appuser
USER appuser

# Copy published application
COPY --from=build /app ./

# Set environment variables
ENV ASPNETCORE_URLS=http://+:80
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Start the application
ENTRYPOINT ["dotnet", "ReadCircle.Api.dll"]