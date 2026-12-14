FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/ backend/
COPY db/ db/
ARG PROJECT
RUN dotnet publish backend/src/${PROJECT} -c Release -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM base AS api
WORKDIR /app/backend/src/AuctionHub.Api
COPY --from=build /out .
COPY frontend /app/frontend
ENTRYPOINT ["dotnet", "AuctionHub.Api.dll"]

FROM base AS worker
WORKDIR /app/backend/src/AuctionHub.Worker
COPY --from=build /out .
ENTRYPOINT ["dotnet", "AuctionHub.Worker.dll"]
