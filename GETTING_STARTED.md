# MotoGPT - Getting Started Guide

## What Was Built

The MotoGPT MVP is now complete! This application demonstrates a motorcycle rental system with:

### Backend (.NET 10)
- **Vehicle Search API** - Browse and filter motorcycles by category, price, make, and location
- **Reservation API** - Create, view, and cancel test drive reservations
- **PostgreSQL Database** - Stores 9 realistic motorcycle records with Entity Framework Core
- **FluentValidation** - Validates reservation requests
- **Scalar API Documentation** - Interactive API explorer (better than Swagger)
- **Domain-Driven Design** - Clean architecture with vertical slices

### Frontend (Node.js MCP Server)
- **OpenAI Apps SDK Integration** - ChatGPT-based interface using Model Context Protocol (MCP)
- **3 ChatGPT Tools**:
  - `search-vehicles` - Find motorcycles by criteria
  - `get-vehicle-details` - View detailed specifications
  - `create-reservation` - Book test drives

### Infrastructure
- **.NET Aspire 13** - Orchestrates all services
- **PgAdmin** - Database management UI
- **Automated Migrations** - Database created and seeded on startup

## Project Structure

```
src/
├── MotoGPT.AppHost/              # Aspire orchestration
│   └── AppHost.cs                # Configures PostgreSQL, API, and Node.js
│
├── MotoGPT.Vehicles.Api/           # .NET 10 Minimal API
│   ├── Features/
│   │   ├── Vehicles/             # Vehicle search domain
│   │   │   ├── Endpoints/        # VehicleEndpoints.cs
│   │   │   ├── Models/           # DTOs (VehicleDto, VehicleSearchQuery)
│   │   │   └── Vehicle.cs        # Domain entity
│   │   └── Reservations/         # Reservation domain
│   │       ├── Endpoints/        # ReservationEndpoints.cs
│   │       ├── Models/           # DTOs (ReservationDto, CreateReservationRequest)
│   │       ├── Validators/       # FluentValidation rules
│   │       └── Reservation.cs    # Domain entity
│   ├── Infrastructure/
│   │   ├── Data/
│   │   │   ├── ApplicationDbContext.cs
│   │   │   ├── Configurations/   # EF Core entity configs
│   │   │   ├── DbSeeder.cs       # 9 motorcycle seed data
│   │   │   └── Migrations/       # EF migrations
│   │   └── Filters/
│   │       └── ValidationFilter.cs
│   ├── Shared/
│   │   └── Models/
│   │       └── PagedResult.cs
│   └── Program.cs                # Minimal API configuration
│
├── MotoGPT.UI.OpenAI/            # Node.js Apps SDK UI MCP Server
│   ├── src/
│   │   ├── server.js             # MCP server exposing the vehicle UI widget
│   │   └── ui/                   # Apps SDK UI widget source
│   └── package.json
│
├── MotoGPT.Tests/                # Integration tests
│   ├── VehicleEndpointTests.cs   # 5 vehicle API tests
│   └── ReservationEndpointTests.cs # 6 reservation API tests
│
└── MotoGPT.ServiceDefaults/      # Shared Aspire services
```

## Running the Application

### Prerequisites
- .NET 10 SDK
- Docker Desktop (for PostgreSQL)
- Node.js 18+ (for OpenAI Apps SDK)

### Option 1: Run with Aspire (Recommended)

```bash
# Start the entire application stack
dotnet run --project src/MotoGPT.AppHost

# Aspire Dashboard will open automatically at:
# https://localhost:17052
```

This starts:
- **PostgreSQL** on a random port (view in Aspire Dashboard)
- **PgAdmin** for database management
- **API Service** at http://localhost:5000
- **OpenAI UI** MCP server (stdio)

### Option 2: Run API Only

```bash
# Terminal 1: Start PostgreSQL manually
docker run --name motogpt-postgres -e POSTGRES_PASSWORD=postgres -p 5432:5432 -d postgres

# Terminal 2: Run the API
cd src/MotoGPT.Vehicles.Api
dotnet run

# API will be at http://localhost:5000
# Scalar API docs at http://localhost:5000/scalar
```

## Exploring the API

### Using Scalar (Interactive API Documentation)

1. Start the application
2. Open http://localhost:5000/scalar
3. Try the endpoints interactively:
   - `GET /api/vehicles` - Search all vehicles
   - `GET /api/vehicles?category=Sport` - Filter by category
   - `GET /api/vehicles/1` - Get vehicle details
   - `POST /api/reservations` - Create a reservation

### Sample API Requests

**Search Sport Bikes:**
```bash
curl "http://localhost:5000/api/vehicles?category=Sport&maxDailyRate=150"
```

**Get Vehicle Details:**
```bash
curl "http://localhost:5000/api/vehicles/1"
```

**Create a Reservation:**
```bash
curl -X POST "http://localhost:5000/api/reservations" \
  -H "Content-Type: application/json" \
  -d '{
    "vehicleId": 1,
    "customerName": "John Doe",
    "customerEmail": "john@example.com",
    "customerPhone": "+1-555-0100",
    "startDate": "2025-12-28",
    "endDate": "2025-12-30"
  }'
```

## Using with ChatGPT Desktop

### Setup MCP Integration

1. Install ChatGPT Desktop App
2. Configure MCP server in settings:

```json
{
  "mcpServers": {
    "motogpt": {
      "command": "node",
      "args": ["/Users/vesselin/Source/Projects/MotoGPT/src/MotoGPT.UI.OpenAI/src/server.js"],
      "env": {
        "API_BASE_URL": "http://localhost:5000"
      }
    }
  }
}
```

3. Restart ChatGPT Desktop
4. Start the MotoGPT application
5. In ChatGPT, ask questions like:
   - "Show me available sport bikes under $150 per day"
   - "I want to reserve the Yamaha YZF-R9 for next weekend"
   - "What cruisers are available in San Francisco?"

## Running Tests

```bash
# Run all integration tests
dotnet test

# Run specific test class
dotnet test --filter FullyQualifiedName~VehicleEndpointTests

# Run with detailed output
dotnet test -v n
```

The tests use Aspire's testing infrastructure to spin up the full application stack, including PostgreSQL.

## Database Access

### Via PgAdmin (when running Aspire)

1. Open Aspire Dashboard at https://localhost:17052
2. Find PgAdmin resource and click the endpoint
3. Login with default credentials (check Aspire logs)
4. Connect to PostgreSQL server
5. Browse the `motogptdb` database

### Via Command Line

```bash
# Get PostgreSQL connection string from Aspire Dashboard
# Then connect using psql:
psql -h localhost -U postgres -d motogptdb

# View tables
\dt

# Query vehicles
SELECT id, make, model, category, "DailyRate" FROM "Vehicles";

# Query reservations
SELECT * FROM "Reservations";
```

## API Endpoints

### Vehicles
- `GET /api/vehicles` - Search vehicles with filters
  - Query params: `category`, `minDailyRate`, `maxDailyRate`, `make`, `location`, `availableOnly`, `page`, `pageSize`
- `GET /api/vehicles/{id}` - Get vehicle details
- `GET /api/vehicles/categories` - List all categories

### Reservations
- `POST /api/reservations` - Create reservation
- `GET /api/reservations/{id}` - Get reservation by ID
- `PUT /api/reservations/{id}/cancel` - Cancel reservation

### Health
- `GET /health` - Health check endpoint

## Sample Data

The database is seeded with 9 motorcycles on startup:

| Make | Model | Category | Engine (cc) | Daily Rate | Location |
|------|-------|----------|-------------|------------|----------|
| Yamaha | YZF-R9 | Sport | 890 | $175 | San Jose |
| Kawasaki | Ninja 400 | Sport | 399 | $110 | San Jose |
| Harley-Davidson | Street Bob 114 | Cruiser | 1868 | $135 | San Francisco |
| Indian | Scout | Cruiser | 1133 | $145 | San Francisco |
| BMW | R 1250 GS | Touring | 1254 | $220 | Los Angeles |
| Kawasaki | Versys 650 | Adventure | 649 | $105 | Oakland |
| Yamaha | MT-07 | Standard | 689 | $95 | San Jose |
| Royal Enfield | Interceptor 650 | Standard | 648 | $80 | Oakland |
| Honda | PCX160 | Scooter | 156 | $70 | San Jose |

## Architecture Highlights

### Vertical Slice Architecture
Each feature (Vehicles, Reservations) is self-contained with its own:
- Endpoints (Minimal API with MapGroup)
- Models (DTOs, requests, queries)
- Validators (FluentValidation)
- Domain entities

### Clean Separation
- **Features/** - Business domains
- **Infrastructure/** - Cross-cutting concerns (DB, filters)
- **Shared/** - Reusable models

### Modern .NET Patterns
- Minimal APIs with typed results
- Endpoint filters for validation
- Scalar for OpenAPI (modern Swagger alternative)
- Entity Framework Core with automatic migrations
- FluentValidation for declarative validation

## Troubleshooting

### PostgreSQL Connection Issues
- Ensure Docker Desktop is running
- Check Aspire Dashboard for actual PostgreSQL port
- Connection string is auto-configured via Aspire

### Migration Issues
```bash
# Remove migration
cd src/MotoGPT.Vehicles.Api
dotnet ef migrations remove

# Create new migration
dotnet ef migrations add InitialCreate

# Apply manually
dotnet ef database update
```

### Node.js MCP Issues
- Ensure Node.js 18+ is installed
- Check `npm install` completed successfully
- Verify API is running at http://localhost:5000
- Check ChatGPT Desktop MCP configuration

## Next Steps

### Enhancements
1. Add authentication (JWT/OAuth)
2. Implement MCP integration (expose APIs to Claude)
3. Add image upload for vehicles
4. Implement payment processing
5. Add email notifications for reservations
6. Create admin dashboard
7. Add vehicle availability calendar
8. Implement review/rating system

### Production Deployment
1. Update connection strings for production PostgreSQL
2. Add proper logging (Application Insights, Serilog)
3. Configure HTTPS certificates
4. Set up CI/CD pipeline
5. Add health checks and monitoring
6. Configure rate limiting
7. Add caching (Redis)

## Resources

- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [Minimal APIs Best Practices](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis)
- [OpenAI Apps SDK Documentation](https://developers.openai.com/apps-sdk)
- [Entity Framework Core Documentation](https://learn.microsoft.com/en-us/ef/core/)
- [FluentValidation Documentation](https://docs.fluentvalidation.net/)
- [Scalar API Documentation](https://github.com/scalar/scalar)

## Support

For issues or questions:
1. Check the Aspire Dashboard logs
2. Review API logs in the console
3. Test endpoints directly using Scalar
4. Check PostgreSQL connection via PgAdmin
