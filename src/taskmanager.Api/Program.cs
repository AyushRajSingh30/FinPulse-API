using taskmanager.Api.Middlewares;
using taskmanager.Api.Startup;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.ConfigureSerilog();

// Add services to the container
builder.Services.AddForwardedHeadersConfiguration();
builder.Services.AddAzureBlobConfiguration(builder.Configuration);
builder.Services.AddMongoDbConfiguration(builder.Configuration);
builder.Services.AddRepositoryInjection();
builder.Services.AddServiceInjection();
builder.Services.AddHttpClient(); // Required by GoogleTokenValidator (userinfo endpoint)
builder.Services.AddHealthCheckerServices(builder.Configuration);
builder.Services.AddRateLimitingConfiguration(builder.Configuration);
builder.Services.AddMvcConfiguration();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerConfiguration();

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseForwardedHeadersConfiguration();
app.UseSwaggerConfiguration();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCorsConfiguration();
app.UseRateLimiter();
app.UseJwtMiddleware();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecksConfiguration();

app.Run();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program { }
