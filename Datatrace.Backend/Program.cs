using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Datatrace.Backend.Data;
using Datatrace.Backend.Repositories;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;
using Datatrace.Backend.Services;
using Polly;
using Polly.Extensions.Http;

var builder = WebApplication.CreateBuilder(args);

// 1. PATRÓN OPTIONS
builder.Services.Configure<PersistenceOptions>(
    builder.Configuration.GetSection("PersistenceSettings"));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection("McpSettings"));

builder.Services.AddHttpClient<McpRouterService>()
    .AddPolicyHandler(GetRetryPolicy());

// 2. BASE DE DATOS SQLITE / EF CORE
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=/app/data/datatrace.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<CsvImportService>();

// 3. REPOSITORIOS DUALES (MEMORIA Y BASE DE DATOS) + ESTADO ACTIVO EN CALIENTE
string defaultMode = builder.Configuration["PersistenceSettings:DefaultMode"] ?? "Connected";
builder.Services.AddSingleton(new ActivePersistenceState(defaultMode));
builder.Services.AddScoped<ConnectedEfRepository>();
builder.Services.AddSingleton<DisconnectedDataSetRepository>();

builder.Services.AddScoped<IDataRepository>(sp =>
{
    var state = sp.GetRequiredService<ActivePersistenceState>();
    return state.CurrentMode.Equals("Connected", StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<ConnectedEfRepository>()
        : sp.GetRequiredService<DisconnectedDataSetRepository>();
});

// 4. AUTENTICACIÓN JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtOptions>();
var key = Encoding.UTF8.GetBytes(jwtSettings?.SecretKey ?? "Datatrace_Clave_Secreta_Super_Segura_2026_JWT_Key!");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings?.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings?.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddControllers();

var app = builder.Build();

// Crear tablas automáticamente si aún no existen
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .OrResult(msg => (int)msg.StatusCode == 503)
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            onRetry: (outcome, timespan, retryCount, context) =>
            {
                Console.WriteLine($"[WARNING] Error temporal ({outcome.Result?.StatusCode}). Reintento {retryCount} en {timespan.TotalSeconds}s...");
            }
        );
}