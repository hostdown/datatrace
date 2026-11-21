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

// 1. PATRÓN OPTIONS (Alimentado desde variables de entorno / .env)
builder.Services.Configure<PersistenceOptions>(
    builder.Configuration.GetSection("PersistenceSettings"));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection("McpSettings"));

builder.Services.AddHttpClient<McpRouterService>()
    .AddPolicyHandler(GetRetryPolicy());

// 2. BASE DE DATOS MYSQL / EF CORE
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:DefaultConnection en las variables de entorno.");

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection está vacía. Revisa el archivo .env.");

var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, serverVersion, mySqlOptions =>
        mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null)));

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
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta configurar JwtSettings en las variables de entorno.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
    throw new InvalidOperationException("JwtSettings:SecretKey está vacía. Revisa el archivo .env.");

var key = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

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
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddControllers();

var app = builder.Build();

// Crear tablas automáticamente en MySQL con reintento ante arranque en frío
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (int attempt = 1; attempt <= 5; attempt++)
    {
        try
        {
            db.Database.EnsureCreated();
            break;
        }
        catch (Exception ex) when (attempt < 5)
        {
            Console.WriteLine($"[MYSQL INIT] Esperando a MySQL (intento {attempt}/5): {ex.Message}");
            Thread.Sleep(3000);
        }
    }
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