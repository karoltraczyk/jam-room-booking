# Jam Room Booking

[![CI](https://github.com/karoltraczyk/jam-room-booking/actions/workflows/ci.yml/badge.svg)](https://github.com/karoltraczyk/jam-room-booking/actions/workflows/ci.yml)

A web API for booking rehearsal rooms for bands. Room owners list their rooms with hourly
prices and opening hours; bands see free slots and book them. Overlapping bookings of the
same room are rejected, also when two people try to book the same slot at the same time.

> **Status:** work in progress. Rooms with opening hours and the free-slot calendar are done;
> bookings, accounts and the Blazor frontend are being built step by step.

## Tech stack

- C# / ASP.NET Core Web API on .NET 10 (LTS)
- PostgreSQL with Entity Framework Core (Npgsql)
- OpenAPI document + Swagger UI
- xUnit v3 for unit tests, plus Testcontainers for integration tests against a real PostgreSQL
- Docker / Docker Compose
- GitHub Actions for CI

## Getting started

### Run everything with Docker

Requires [Docker](https://docs.docker.com/get-docker/).

```bash
docker compose up --build
```

The API listens on http://localhost:8080. Check that it is running and connected to the database:

```bash
curl http://localhost:8080/health   # Healthy
```

Explore and try the API in Swagger UI at http://localhost:8080/swagger.

### Run the API locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker.

```bash
docker compose up -d db                     # start only PostgreSQL
dotnet run --project src/JamRoomBooking.Api # uses the connection string from appsettings.Development.json
```

## API overview

| Method | Path | Description |
| ------ | ---- | ----------- |
| `POST` | `/rooms` | Create a room with hourly price, time zone and weekly opening hours |
| `GET` | `/rooms` | List rooms |
| `GET` | `/rooms/{id}` | Room details |
| `PUT` | `/rooms/{id}` | Replace room data and opening hours |
| `GET` | `/rooms/{id}/slots?from=2027-01-04&to=2027-01-10` | Free one-hour slots between two local dates (max 31 days) |

Example: create a room open on Mondays from 18:00 to midnight.

```bash
curl -X POST http://localhost:8080/rooms -H "Content-Type: application/json" -d '{
  "name": "Room A",
  "hourlyPrice": 60,
  "timeZoneId": "Europe/Warsaw",
  "openingHours": [{ "dayOfWeek": "Monday", "opensAtHour": 18, "closesAtHour": 24 }]
}'
```

### How time is handled

- **Opening hours are local wall-clock time** of the room (`"Monday 18-24"`), because that is how
  owners think about them. Each room stores its IANA time zone, e.g. `Europe/Warsaw`.
- **Points in time are UTC.** Slots are computed by converting opening and closing to UTC and
  stepping one hour at a time in UTC. On daylight saving days this gives 23 or 25 hours of slots,
  with no missing or duplicated hours. Bookings will be stored as `timestamptz`.
- **Responses carry the room's offset**, e.g. `2027-01-04T18:00:00+01:00`: unambiguous and readable.
- The current time comes from `TimeProvider`, so tests can control it.

## Running tests

Docker must be running: integration tests start a throwaway PostgreSQL container with Testcontainers.

```bash
dotnet test
```

## Database migrations

The schema is managed with EF Core migrations and applied automatically when the API starts.
To add a migration after changing the model:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/JamRoomBooking.Api --output-dir Data/Migrations
```

## Project structure

```
src/JamRoomBooking.Api/                 ASP.NET Core API (endpoints, domain logic, EF Core)
  Features/Rooms/                       Rooms: entity, endpoints, validation, slot calculation
tests/JamRoomBooking.UnitTests/         Fast tests of pure logic (e.g. slot calculation)
tests/JamRoomBooking.IntegrationTests/  API tests against a real PostgreSQL in Docker
```

The API is a single project organised by feature folders. The domain is small, so separate
Domain/Application/Infrastructure projects would add ceremony without a clear benefit yet.

Data rules are enforced twice on purpose: the API validates requests and returns readable
`400 ValidationProblem` responses, and PostgreSQL constraints (check constraints, keys) reject
invalid data even if a bug ever slips past the API.

## License

[MIT](LICENSE)
