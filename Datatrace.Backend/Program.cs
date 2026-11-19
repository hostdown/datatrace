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

// 2. BASE DE DATOS SQLITE
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=/app/data/datatrace.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<CsvImportService>();

// 3. INYECCIÓN DE DEPENDENCIAS DEL REPOSITORIO
string defaultMode = builder.Configuration["PersistenceSettings:DefaultMode"] ?? "Disconnected";
if (defaultMode.Equals("Connected", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IDataRepository, ConnectedEfRepository>();
    Console.WriteLine("[CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Connected (EF Core / SQLite)");
}
else
{
    builder.Services.AddSingleton<IDataRepository, DisconnectedDataSetRepository>();
    Console.WriteLine("[CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Disconnected (DataSet en memoria)");
}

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

// Crear automáticamente la base de datos y la tabla TaskTelemetry si aún no existen
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// 5. ACTIVAR MIDDLEWARES DE SEGURIDAD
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
                Console.WriteLine($"[WARNING] Error temporal ({outcome.Result?.StatusCode}). Reintento {retryCount} en {timespan.TotalSeconds} segundos...");
            }
        );
}