# AuctionHub

## Prerequisites
- .NET SDK 10.0.100 (or newer 10.0.x)
- Docker + Docker Compose

## Development

1. Starting the database:
```sh
docker compose up -d
```

2. Starting the backend:
```sh
dotnet run --project backend/src/AuctionHub.Api --launch-profile https
```

In another terminal:
```sh
dotnet run --project backend/src/AuctionHub.Worker
```

The API and Worker are separate processes.

## Deployment

Create a `.env` file based on the `.env.example`.

Run the service:
```sh
docker compose -f compose.prod.yaml up -d --build
```
