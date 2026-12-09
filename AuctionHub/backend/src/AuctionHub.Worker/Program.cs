using AuctionHub.Worker.Workers;
using Dapper;

var builder = Host.CreateApplicationBuilder(args);

var connectionString =
    builder.Configuration["DATABASE_URL"] ?? throw new Exception("DATABASE_URL is not set");

DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.AddNpgsqlDataSource(connectionString);

builder.Services.AddHostedService<OutboxWorker>();
builder.Services.AddHostedService<Scheduler>();

var host = builder.Build();
host.Run();
