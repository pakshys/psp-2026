using AuctionHub.Application.Options;
using AuctionHub.Domain.Accounts;
using AuctionHub.Infrastructure;
using AuctionHub.Worker.Workers;
using Dapper;
using Npgsql;

var builder = Host.CreateApplicationBuilder(args);

var connectionString =
    builder.Configuration["DATABASE_URL"] ?? throw new Exception("DATABASE_URL is not set");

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
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);

builder.Services.AddHostedService<OutboxWorker>();
builder.Services.AddHostedService<Scheduler>();

builder.Services.AddSingleton<IAuctionPolicy, AscendingPolicy>();
builder.Services.AddSingleton<IAuctionPolicy, DescendingPolicy>();
builder.Services.AddSingleton<IAuctionPolicy, SealedPolicy>();


var pushOptions = builder.Configuration.GetSection("Push").Get<PushOptions>() ?? new PushOptions();
if (string.IsNullOrWhiteSpace(pushOptions.VapidPublicKey) ||
    string.IsNullOrWhiteSpace(pushOptions.VapidPrivateKey) ||
    string.IsNullOrWhiteSpace(pushOptions.VapidSubject))
    throw new Exception("Push:VapidPublicKey, Push:VapidPrivateKey and Push:VapidSubject must be set");
builder.Services.AddSingleton(pushOptions);

// §19.2: never follow redirects to other hosts
var pushHttp = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
{
    Timeout = TimeSpan.FromSeconds(10)
};
builder.Services.AddSingleton(sp => new PushAdapter(pushHttp, pushOptions));
builder.Services.AddHostedService<PushDeliveryWorker>();

var host = builder.Build();
host.Run();

sealed class IdentityNameTranslator : INpgsqlNameTranslator
{
    public string TranslateTypeName(string name) => name;
    public string TranslateMemberName(string name) => name;
}
