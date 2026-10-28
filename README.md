# PhysicianAPI

A RESTful Physician Management API built with **ASP.NET Core .NET 10**, **Dapper**, **SQL Server**, and **Redis**. The project demonstrates CRUD operations, asynchronous database access, distributed caching, dependency injection, structured logging, and API error handling.

## Features

- CRUD operations for physicians
- ASP.NET Core Web API with Swagger/OpenAPI
- Dapper for lightweight data access
- SQL Server with parameterized queries
- Asynchronous database operations using `async`/`await`
- Redis distributed caching for GET endpoints
- Five-minute cache expiration
- Cache hit/miss logging
- Dependency injection for database connections and repositories
- Centralized API error responses
- HTTP status codes for common outcomes, including `404 Not Found` and `409 Conflict`
- Docker-based local Redis setup

## Tech Stack

| Technology | Purpose |
|---|---|
| C# | Programming language |
| .NET 10 | Web API framework |
| ASP.NET Core Web API | REST endpoints |
| Dapper | Database access |
| SQL Server | Relational database |
| Redis | Distributed caching |
| Docker Desktop | Local Redis container |
| Redis Insight | Redis key inspection |
| Swagger | API documentation and testing |
| Git | Version control |

## Architecture

```text
Client / Swagger
       |
       v
ASP.NET Core Web API
       |
       v
PhysiciansController
       |
       +---- Redis Cache
       |
       v
PhysicianRepository
       |
       v
Dapper + SQL Server
       |
       v
PhysicianDb
```

**Caching strategy:** Cache-aside. The API checks Redis first. On a cache miss, it retrieves data from SQL Server and stores the result in Redis for five minutes.

SQL Server remains the source of truth; Redis stores temporary cached data.

## Database Setup

Create a SQL Server database named `PhysicianDb` and run:

```sql
CREATE TABLE Physicians
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Specialty NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    YearsOfExperience INT NOT NULL
        CHECK (YearsOfExperience >= 0),
    CreatedAt DATETIME2 NOT NULL
        DEFAULT SYSUTCDATETIME()
);
```

Configure the SQL Server connection string in your local configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=PhysicianDb;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

Adjust the server name and authentication settings to match your environment.

## Redis Setup

Install Docker Desktop, then start a local Redis container:

```bash
docker run -d --name physician-redis -p 6379:6379 redis:latest
```

Configure the Redis connection in `appsettings.json`:

```json
{
  "Redis": {
    "ConnectionString": "localhost:6379"
  }
}
```

The application uses the `PhysicianAPI:` key prefix. Cached GET responses expire after five minutes.

To inspect Redis keys and cached values, connect Redis Insight to `localhost:6379`.

## Run the API

1. Clone the repository:

   ```bash
   git clone <YOUR_REPOSITORY_URL>
   ```

2. Open the solution in Visual Studio or navigate to the project directory.

3. Restore dependencies:

   ```bash
   dotnet restore
   ```

4. Ensure SQL Server and Redis are running and configured.

5. Start the application:

   ```bash
   dotnet run
   ```

6. Open the Swagger URL shown in the console output.

For local development, Swagger is enabled when the application runs in the Development environment.

## API Endpoints

Base route: `/api/physicians`

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/physicians` | Retrieve all physicians |
| GET | `/api/physicians/{id}` | Retrieve a physician by ID |
| POST | `/api/physicians` | Create a physician |
| PUT | `/api/physicians/{id}` | Update a physician |
| DELETE | `/api/physicians/{id}` | Delete a physician |

### Sample Request — Create Physician

```json
{
  "fullName": "Dr. Amit Sharma",
  "specialty": "Cardiology",
  "email": "amit.sharma@example.com",
  "yearsOfExperience": 10
}
```

A successful creation returns `201 Created`. An email uniqueness conflict returns `409 Conflict`.

## Redis Caching Behavior

1. The client calls a GET endpoint.
2. The API checks Redis for the corresponding cache key.
3. On a cache hit, the API returns the cached response.
4. On a cache miss, the API retrieves data from SQL Server using Dapper.
5. The API stores the retrieved data in Redis with a five-minute expiration.

Cache invalidation should be applied after create, update, and delete operations so subsequent GET requests don't return stale data.

## Configuration and Security

- Never commit passwords, API keys, access tokens, or production connection strings.
- Use User Secrets for local development secrets where appropriate.
- Use environment variables or Azure App Service application settings for deployment configuration.
- Keep `appsettings.json` limited to safe defaults.
- Use secure authentication and TLS when exposing the API outside local development.
- Restrict access to Redis and SQL Server in deployed environments.

## Learning Outcomes

This project provides hands-on practice with:

- REST API design and HTTP status codes
- Repository pattern and dependency injection
- Dapper and parameterized SQL queries
- Asynchronous programming in C#
- Redis distributed caching
- Docker-based local infrastructure
- Logging, error handling, and API testing
- Configuration management and Git best practices

## Future Improvements

- Automated unit and integration tests
- JWT authentication and role-based authorization
- Rate limiting
- Health checks for SQL Server and Redis
- Cache invalidation after all write operations
- CI/CD pipeline using GitHub Actions
- Azure deployment with managed database and Redis services

## Author

**Rohit Nanher**

.NET Backend Developer | ASP.NET Core | C# | SQL Server | Dapper | Redis
