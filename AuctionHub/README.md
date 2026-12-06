# AuctionHub

## Prerequisites
- .NET SDK 10.0.100 (or newer 10.0.x)
- Docker + Docker Compose

## Start services

1. Starting the database:
```sh
docker compose up -d
```

2. Starting the backend:
```sh
cd backend
dotnet run --project src/AuctionHub.Api
```

```sh
cd backend
dotnet run --project src/AuctionHub.Worker
```

The API and Worker are separate processes.

## Tests

```sh
cd backend
dotnet test
```