# Jam Room Booking

[![CI](https://github.com/karoltraczyk/jam-room-booking/actions/workflows/ci.yml/badge.svg)](https://github.com/karoltraczyk/jam-room-booking/actions/workflows/ci.yml)

A web API for booking rehearsal rooms for bands. Room owners list their rooms with hourly
prices and opening hours; bands see free slots and book them. Overlapping bookings of the
same room are rejected, also when two people try to book the same slot at the same time.

> **Status:** work in progress. The project skeleton is in place (API, database, tests, CI);
> the booking features are being built step by step.

## Tech stack

- C# / ASP.NET Core Web API on .NET 10 (LTS)
- PostgreSQL with Entity Framework Core (Npgsql)
- xUnit v3 + Testcontainers for integration tests against a real PostgreSQL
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

### Run the API locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker.

```bash
docker compose up -d db                     # start only PostgreSQL
dotnet run --project src/JamRoomBooking.Api # uses the connection string from appsettings.Development.json
```

## Running tests

Docker must be running: integration tests start a throwaway PostgreSQL container with Testcontainers.

```bash
dotnet test
```

## Project structure

```
src/JamRoomBooking.Api/                 ASP.NET Core API (endpoints, domain logic, EF Core)
tests/JamRoomBooking.IntegrationTests/  API tests against a real PostgreSQL in Docker
```

The API is a single project organised by feature folders. The domain is small, so separate
Domain/Application/Infrastructure projects would add ceremony without a clear benefit yet.

## License

[MIT](LICENSE)
