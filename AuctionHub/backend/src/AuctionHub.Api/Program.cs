using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using AuctionHub.Infrastructure.Repositories;
using AuctionHub.Infrastructure.Utilities;
using Dapper;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration["DATABASE_URL"] ?? throw new Exception("DATABASE_URL is not set");

DbSetup.Migrate(connectionString);
DefaultTypeMap.MatchNamesWithUnderscores = true;

// Add services to the container.
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<ITokenGenerator, TokenGenerator>();
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    DbSetup.Seed(connectionString);
    app.MapOpenApi();
}

// Example DB usage
app.MapGet(
    "/debug/cancelled-auctions",
    async (Npgsql.NpgsqlDataSource db) =>
    {
        await using var conn = await db.OpenConnectionAsync();

        var rows = await conn.QueryAsync<CancelledAuctionRow>(
            """
            SELECT
                u.id as user_id,
                u.display_name,
                a.cancellation_reason
            FROM auctions AS a
            JOIN users AS u ON u.id = a.seller_id
            WHERE a.state = 'CANCELLED'
            """
        );

        return Results.Ok(rows);
    }
);

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Result type for the example
public sealed record CancelledAuctionRow(Guid UserId, string DisplayName, string? CancellationReason);
