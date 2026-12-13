using AuctionHub.Application.Errors;
using AuctionHub.Application.Identity;
using AuctionHub.Api;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using AuctionHub.Domain.Accounts;
using Microsoft.AspNetCore.Mvc;
using AuctionHub.Infrastructure.Persistence;
using AuctionHub.Infrastructure.Repositories;
using AuctionHub.Infrastructure.Utilities;
using Dapper;
using Microsoft.AspNetCore.Http.Features;
using Npgsql;
using AuctionHub.Infrastructure.HealthChecks;
using AuctionHub.Api.Middleware;
using System.Text.Json.Serialization;
using AuctionHub.Api.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.FileProviders;
using AuctionHub.Application.Options;
using AuctionHub.Infrastructure.Storage;
using AuctionHub.Domain.Moderation;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration["DATABASE_URL"] ?? throw new Exception("DATABASE_URL is not set");

var pushOptions = builder.Configuration.GetSection("Push").Get<PushOptions>() ?? new PushOptions();
if (string.IsNullOrWhiteSpace(pushOptions.VapidPublicKey))
    throw new Exception("Push:VapidPublicKey is not set");
builder.Services.AddSingleton(pushOptions);
DbSetup.Migrate(connectionString);
DefaultTypeMap.MatchNamesWithUnderscores = true;

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.MapEnum<Role>("role", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<AuctionType>("type", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<AuctionState>("state", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<AuctionCategory>("category", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<OfferKind>("offer_kind", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<OutboxKind>("event_kind", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<AuctionOutcome>("outcome", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<NotificationType>("notification_type", new IdentityNameTranslator());
dataSourceBuilder.MapEnum<AuditActionType>("audit_action", new IdentityNameTranslator());
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);

var imagePath = Path.GetFullPath(
    Path.Combine(
        builder.Environment.ContentRootPath,
        "..",
        "..",
        "..",
        builder.Configuration["Storage:ImagePath"] ?? throw new Exception("ImagePath is not set")
    )
);
builder.Services.AddSingleton<IImageStorage>(new LocalImageStorage(imagePath));

// Add services to the container.
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IIdempotencyStore, IdempotencyStore>();
builder.Services.AddScoped<IAuctionRepository, AuctionRepository>();
builder.Services.AddScoped<IImageRepository, ImageRepository>();
builder.Services.AddScoped<IAuctionTransitions, AuctionTransitions>();
builder.Services.AddScoped<IOfferRepository, OfferRepository>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenGenerator, TokenGenerator>();
builder.Services.AddSingleton<IEventStreamService, EventStreamService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<ImageService>();
builder.Services.AddSingleton<IImageProcessor, ImageProcessor>();
builder.Services.AddScoped<IAuditRepository, AuditRepository>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IWatchlistRepository, WatchlistRepository>();
builder.Services.AddScoped<WatchlistService>();
builder.Services.AddScoped<IdentityService>();
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
builder.Services.AddScoped<PushSubscriptionService>();
builder.Services.AddScoped<ModerationService>();
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddScoped<AuctionQueryService>();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddHealthChecks().AddCheck<HealthCheck>("database");

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<OfferService>();
builder.Services.AddScoped<SettlementService>();
builder.Services.AddScoped<IAuctionPolicy, AscendingPolicy>();
builder.Services.AddScoped<IAuctionPolicy, DescendingPolicy>();
builder.Services.AddScoped<IAuctionPolicy, SealedPolicy>();
builder.Services.AddScoped<IIdentityService, AuctionHub.Api.Services.IdentityService>();

builder.Services
    .AddAuthentication(SessionAuthHandler.Scheme)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthHandler>(SessionAuthHandler.Scheme, null);
builder.Services.AddAuthorization();

builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var fields = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                x => x.Key,
                x => string.Join(" ", x.Value!.Errors.Select(e =>
                    string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)));

        var details = new Dictionary<string, object> { ["fields"] = fields };
        var traceId = context.HttpContext.TraceIdentifier;
        var body = new AuctionHub.Api.Contracts.Common.ErrorResponse(
            new AuctionHub.Api.Contracts.Common.ErrorInfo("VALIDATION_ERROR", "Request validation failed.", details, traceId),
            DateTimeOffset.UtcNow);

        return new BadRequestObjectResult(body);
    };
});

var app = builder.Build();

var frontendPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "..", "frontend")
);
var frontendFiles = new PhysicalFileProvider(frontendPath);

app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendFiles });
app.UseStaticFiles(new StaticFileOptions { FileProvider = frontendFiles });

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    DbSetup.Seed(connectionString, app.Services.GetRequiredService<IPasswordHasher>());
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

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<CsrfMiddleware>();
app.UseAuthorization();

var api = app.MapGroup("/api/v1");
api.MapControllers();

app.Run();

sealed class IdentityNameTranslator : INpgsqlNameTranslator
{
    public string TranslateTypeName(string name) => name;
    public string TranslateMemberName(string name) => name;
}
