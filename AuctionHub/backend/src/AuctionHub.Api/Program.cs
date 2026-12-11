using AuctionHub.Application.Errors;
using AuctionHub.Application.Identity;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using AuctionHub.Infrastructure.Persistence;
using AuctionHub.Infrastructure.Repositories;
using AuctionHub.Infrastructure.Utilities;
using Dapper;
using Microsoft.AspNetCore.Http.Features;
using Npgsql;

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
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IAuctionRepository, AuctionRepository>();
builder.Services.AddScoped<IdentityService>();
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    DbSetup.Seed(connectionString);
    app.MapOpenApi();


    // Test identity service methods
    /*
    await using var scope = app.Services.CreateAsyncScope();

    var identityService = scope.ServiceProvider.GetRequiredService<IdentityService>();

    var input1 = new RegisterInput("test1@example.com", "test1", "test123456789", "iPhone S20 X Pro Ultra Max Plus");
    var input2 = new RegisterInput("t", "a", "b", "Windows Phone");
    AuthResult authResult;

    try
    {
        authResult = await identityService.RegisterAsync(input1);
        Console.WriteLine(authResult);

        var result2 = await identityService.AuthenticateAsync(authResult.SessionToken);
        Console.WriteLine(result2);
    }
    catch (Exception e)
    {
        Console.WriteLine(e);
    }

    try
    {
        await identityService.RegisterAsync(input2);
    }
    catch (AppValidationException e)
    {
        foreach (var field in e.Details!)
        {
            Console.WriteLine($"{field.Key}, {field.Value}");
        }
    }

    var input3 = new LoginInput("test1@example.com", "test123456789", "");
    try
    {
        var result1 = await identityService.LoginAsync(input3);
        Console.WriteLine(result1);

        var result3 = await identityService.ListActiveSessionsAsync(result1.User.Id);
        foreach (var item in result3)
            Console.WriteLine($"{item.Id}, {item.UserId}, {item.TokenHash}, {item.CsrfTokenHash}, {item.CreatedAt}, {item.ExpiresAt}, {item.RevokedAt}, {item.DeviceLabel}");
    }
    catch (Exception e)
    {
        Console.WriteLine(e);
    }
    */

}

app.UseHttpsRedirection();

app.UseAuthorization();

var api = app.MapGroup("/api/v1");
api.MapControllers();

app.Run();
