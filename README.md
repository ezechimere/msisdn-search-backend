# MSISDN Search Platform - Backend API

REST API for searching and managing telecom MSISDN records. Built with ASP.NET Core 8.

## What it does

Provides search capabilities for mobile subscriber numbers (MSISDNs) with support for single lookups, bulk searches, and file uploads. Includes admin dashboard for record management.

## Stack

- ASP.NET Core 8.0
- PostgreSQL 14
- Redis (caching)
- Elasticsearch (search)
- Entity Framework Core

## Getting started

You'll need PostgreSQL, Redis, and Elasticsearch running locally. Easiest way is Docker:

```bash
docker run -d --name postgres -e POSTGRES_PASSWORD=pass123 -p 5432:5432 postgres:14
docker run -d --name redis -p 6379:6379 redis:7-alpine
docker run -d --name elasticsearch -p 9200:9200 -e "discovery.type=single-node" docker.elastic.co/elasticsearch/elasticsearch:8.11.0
```

Copy `appsettings.example.json` to `appsettings.json` and update connection strings.

Run migrations:
```bash
dotnet ef database update
```

Start the API:
```bash
dotnet run --launch-profile https
```

API runs at https://localhost:7176 (Swagger at /swagger)

## Project structure

- Controllers: API endpoints
- Services: Business logic
- Repositories: Data access
- Models: Database entities
- DTOs: Request/response objects

## Main endpoints

**Search:**
- POST /api/search/single - Single MSISDN lookup
- POST /api/search/bulk - Multiple MSISDNs
- POST /api/search/bulk-file - File upload (CSV, Excel, TXT)

**Admin (requires JWT):**
- POST /api/admin/login
- GET /api/admin/statistics
- POST /api/admin/records/bulk-upload
- DELETE /api/admin/records

**Export:**
- POST /api/export/csv
- POST /api/export/excel

## Admin setup

Create the default admin account in PostgreSQL:

```sql
INSERT INTO admin_users (username, password_hash, email, role, is_active, created_at)
VALUES ('admin', '$2a$11$...', 'admin@example.com', 'Admin', true, CURRENT_TIMESTAMP);
```

Password hash needs to be generated with BCrypt (default password should be Admin@123).

## Configuration

All settings in appsettings.json:
- Database connection string
- JWT secret key (min 32 chars)
- Redis connection
- Elasticsearch URL

Don't commit appsettings.json - use appsettings.example.json as template.

## Notes

Built as part of a telecom data management project. Uses repository pattern with dependency injection throughout. JWT authentication for admin endpoints only - public search is open.

## Author

**Conrad Mba**  
Software Engineer | Data Engineering & Real-Time Systems | Kafka Specialist

- LinkedIn: https://www.linkedin.com/in/conrad-mba/
- GitHub: https://github.com/ezechimere
- Email: mbaconrad@gmail.com