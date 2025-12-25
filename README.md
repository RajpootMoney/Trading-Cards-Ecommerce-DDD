# Trading Card Commerce - Enterprise E-Commerce Application

An enterprise-grade e-commerce application for trading cards built with **.NET 8**, following **Domain-Driven Design (DDD)** principles and **CQRS** pattern.

## 🏗️ Architecture

This application follows a clean, layered architecture with clear separation of concerns:

### **Domain Layer** (`TradingCardCommerce.Domain`)
- **Entities**: Core business entities (User, TradingCard, Listing, Order, OrderItem)
- **Value Objects**: Immutable objects (Money, CardCondition)
- **Domain Events**: Events that represent important domain occurrences
- **Repository Interfaces**: Contracts for data access (dependency inversion)

### **Application Layer** (`TradingCardCommerce.Application`)
- **Commands**: Write operations (CreateUser, CreateListing, PlaceOrder)
- **Queries**: Read operations (GetAllUsers, GetAllListings)
- **Handlers**: CQRS handlers that process commands and queries
- **DTOs**: Data Transfer Objects for API responses
- **Validators**: FluentValidation validators for input validation

### **Infrastructure Layer** (`TradingCardCommerce.Infrastructure`)
- **DbContext**: Entity Framework Core configuration
- **Repositories**: Implementation of repository interfaces
- **Message Queue**: ElasticMQ integration for async messaging
- **Data Seeding**: Initial data population

### **Presentation Layer** (`TradingCardCommerce.Presentation`)
- **Controllers**: RESTful API endpoints
- **Middleware**: Request/response pipeline configuration

## 🚀 Technologies

- **.NET 8.0** - Latest .NET framework
- **Entity Framework Core 8.0** - ORM for data access
- **SQLite** - Lightweight database
- **MediatR** - CQRS implementation
- **FluentValidation** - Input validation
- **ElasticMQ** - Message queue (SQS-compatible)
- **JWT Bearer Authentication** - Stateless authentication
- **BCrypt** - Password hashing
- **Serilog** - Structured logging
- **Docker** - Containerization

## 📋 DDD Concepts Implemented

1. **Aggregate Roots**: User, Listing, Order
2. **Entities**: TradingCard, OrderItem
3. **Value Objects**: Money, CardCondition
4. **Domain Events**: OrderPlacedEvent, ListingCreatedEvent
5. **Repository Pattern**: Abstracted data access
6. **Factory Methods**: Controlled entity creation
7. **CQRS**: Separation of commands and queries
8. **Dependency Inversion**: Interfaces in domain, implementations in infrastructure

### 📚 DDD Documentation

For detailed explanations of DDD principles used in this application, see:
- **[DDD_PRINCIPLES.md](TradingCardCommerce.Domain/DDD_PRINCIPLES.md)** - Comprehensive guide explaining each DDD concept, why it's used, and what problems it solves

### 🏢 Enterprise Features Guide

For recommendations on enterprise-grade features for e-commerce applications, see:
- **[ENTERPRISE_FEATURES.md](ENTERPRISE_FEATURES.md)** - Complete guide on enterprise features, technologies, and implementation priorities

### 🔍 LINQ Best Practices

For a comprehensive guide on LINQ best practices and optimizations used in this codebase, see:
- **[LINQ_BEST_PRACTICES.md](LINQ_BEST_PRACTICES.md)** - Detailed guide on LINQ patterns, performance optimizations, and best practices

### 🔒 API Security Implementation

For details on all implemented API security features, see:
- **[API_SECURITY_IMPLEMENTATION.md](API_SECURITY_IMPLEMENTATION.md)** - Complete guide on implemented security features
- **[API_SECURITY_RECOMMENDATIONS.md](API_SECURITY_RECOMMENDATIONS.md)** - Recommendations and best practices

### 🧪 Unit Testing

For comprehensive unit testing guide and best practices, see:
- **[UNIT_TESTING_GUIDE.md](TradingCardCommerce.Tests/UNIT_TESTING_GUIDE.md)** - Complete guide on unit testing concepts, patterns, and best practices

### ⚠️ Runtime Error Prevention

For analysis of potential runtime errors and fixes applied, see:
- **[RUNTIME_ERROR_ANALYSIS.md](RUNTIME_ERROR_ANALYSIS.md)** - Complete analysis of runtime errors found and fixed

## 🐳 Running with Docker

### Prerequisites
- Docker Desktop installed
- Docker Compose installed

### Quick Start

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd DDD-Project
   ```

2. **Build and run with Docker Compose**
   ```bash
   docker-compose up --build
   ```

3. **Access the API**
   - API: http://localhost:8080
   - Swagger UI: http://localhost:8080/swagger
   - ElasticMQ: http://localhost:9325

### Docker Services

- **API Service**: The main application running on port 8080
- **ElasticMQ**: Message queue service on ports 9324 (SQS) and 9325 (REST)

## 🛠️ Development

### Running Locally

1. **Restore dependencies**
   ```bash
   dotnet restore
   ```

2. **Build the solution**
   ```bash
   dotnet build
   ```

3. **Run the application**
   ```bash
   cd TradingCardCommerce.Presentation
   dotnet run
   ```

4. **Access Swagger UI**
   - Navigate to: https://localhost:5001/swagger

### Database

The application uses SQLite with automatic database creation and seeding. The database file (`tradingcards.db`) will be created in the project root on first run.

## 📚 API Endpoints

### Authentication (Public)
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login and get JWT token
- `GET /api/auth/me` - Get current user (requires authentication)

### Users (Protected)
- `GET /api/users` - Get all users
- `GET /api/users/{id}` - Get user by ID
- `POST /api/users` - Create new user

### Trading Cards (Public)
- `GET /api/tradingcards` - Get all trading cards

### Listings
- `GET /api/listings` - Get all listings (public)
- `POST /api/listings` - Create new listing (requires Seller/Admin role)

### Orders (Protected)
- `POST /api/orders` - Place an order (requires Buyer/Seller/Admin role)

### Health Checks (Public)
- `GET /health/ready` - Application readiness check
- `GET /health/live` - Application liveness check

## 📦 Sample Data

The application includes seed data:
- **5 Users** with initial balances
- **10 Trading Cards** (Pokemon, Magic: The Gathering, Yu-Gi-Oh!)
- **10 Listings** with various prices and conditions

## 🎯 Key Features

- ✅ **CQRS Pattern**: Commands and Queries separated
- ✅ **DDD Principles**: Aggregates, Entities, Value Objects
- ✅ **Repository Pattern**: Abstracted data access
- ✅ **JWT Authentication**: Stateless, secure authentication
- ✅ **Role-Based Access Control (RBAC)**: Buyer, Seller, Admin roles
- ✅ **Policy-Based Authorization**: Flexible authorization policies
- ✅ **Password Hashing**: BCrypt with automatic salt
- ✅ **FluentValidation**: Input validation
- ✅ **ElasticMQ Integration**: Message queue for async operations
- ✅ **Enterprise Logging**: Serilog with structured logging
- ✅ **Global Exception Handling**: Consistent error responses
- ✅ **Health Checks**: Database and application health monitoring
- ✅ **Docker Support**: Containerized application
- ✅ **SQLite Database**: Lightweight, file-based database
- ✅ **Comprehensive Comments**: Detailed explanations of DDD and security concepts

## 📝 Notes

- The application uses **.NET 8.0** (latest stable version)
- **ElasticMQ** runs in a separate Docker container for message queuing
- Database is automatically created and seeded on first run
- All DDD concepts are thoroughly documented with comments
- **JWT Authentication** is configured - use `/api/auth/login` to get tokens
- **Default Password** for seed users: `Password123!`
- **Seed User Roles**: 
  - john_doe: Buyer
  - jane_smith: Seller
  - bob_wilson: Buyer
  - alice_brown: Admin
  - charlie_davis: Seller

## 🔐 Authentication

The application implements enterprise-grade authentication:

1. **JWT Tokens**: Stateless authentication with token expiration
2. **Password Hashing**: BCrypt with automatic salt
3. **Role-Based Access Control**: Buyer, Seller, Admin roles
4. **Policy-Based Authorization**: Flexible permission system

See [AUTHENTICATION_IMPLEMENTATION.md](AUTHENTICATION_IMPLEMENTATION.md) for detailed documentation.

## 👨‍💻 Developer

Built by a 3-year experienced .NET developer showcasing enterprise-grade development skills.

---

**Built with ❤️ using Domain-Driven Design principles**

