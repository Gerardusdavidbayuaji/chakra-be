using System.Text.Json.Serialization;
using Chakra.API.Configurations;
using Chakra.API.Endpoints;
using Chakra.API.Middlewares;


var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services
    .AddPersistence(builder.Configuration)
    .AddMediatRSetup()
    .AddValidationSetup()
    .AddApplicationSetup(builder.Configuration)
    .AddOpenApiSetup()
    .AddAuthSetup(builder.Configuration)
    .AddNotificationSetup(builder.Configuration)
    .AddMidtransSetup(builder.Configuration)
    .AddSchedulerSetup(builder.Configuration, builder.Environment);

var app = builder.Build();

app.Logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
app.Logger.LogInformation("Application: {App}", app.Environment.ApplicationName);

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<EnsureUserMiddleware>();

app.UseOpenApiSetup();
app.UseCors();

// Versi API ditetapkan sekali di sini; file endpoint tidak mengulang prefix (rest-api-design §1)
var api = app.MapGroup("api/v1");

api.MapPremiumEndpoints();
api.MapInstallmentEndpoints();
api.MapPaymentEndpoints();
api.MapUserEndpoints();
api.MapTelegramEndpoints();
api.MapMidtransEndpoints();

if (app.Environment.IsDevelopment())
{
    api.MapOutboxEndpoints();
    api.MapSchedulerEndpoints();
}

app.Run();