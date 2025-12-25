# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY TradingCardCommerce.sln .
COPY TradingCardCommerce.Domain/*.csproj ./TradingCardCommerce.Domain/
COPY TradingCardCommerce.Application/*.csproj ./TradingCardCommerce.Application/
COPY TradingCardCommerce.Infrastructure/*.csproj ./TradingCardCommerce.Infrastructure/
COPY TradingCardCommerce.Presentation/*.csproj ./TradingCardCommerce.Presentation/

# Restore dependencies
RUN dotnet restore TradingCardCommerce.sln

# Copy all source files
COPY TradingCardCommerce.Domain/ ./TradingCardCommerce.Domain/
COPY TradingCardCommerce.Application/ ./TradingCardCommerce.Application/
COPY TradingCardCommerce.Infrastructure/ ./TradingCardCommerce.Infrastructure/
COPY TradingCardCommerce.Presentation/ ./TradingCardCommerce.Presentation/

# Build the application
WORKDIR /src/TradingCardCommerce.Presentation
RUN dotnet build -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Copy published application
COPY --from=publish /app/publish .

# Expose port
EXPOSE 8080
EXPOSE 8081

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Run the application
ENTRYPOINT ["dotnet", "TradingCardCommerce.Presentation.dll"]

