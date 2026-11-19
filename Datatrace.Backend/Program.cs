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

// 1. PATRÓN OPTIONS: Registrar la sección 'PersistenceSettings'
builder.Services.Configure<PersistenceOptions>(
    builder.Configuration.GetSection("PersistenceSettings"));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection("McpSettings"));
builder.Services.AddHttpClient<McpRouterService>();

// 2. BASE DE DATOS CONECTADA: Registrar AppDbContext con SQL Server
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=localhost,1433;Database=DatatraceDb;TrustServerCertificate=True;";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<CsvImportService>();
builder.Services.AddHttpClient<McpRouterService>();

// 3. LEER MODO INICIAL: Leer el parámetro del appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

string defaultMode = builder.Configuration["PersistenceSettings:DefaultMode"] ?? "Disconnected";
if (defaultMode.Equals("Connected", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IDataRepository, ConnectedEfRepository>();
}
else
{
    builder.Services.AddSingleton<IDataRepository, DisconnectedDataSetRepository>();
}

// 4. INYECCIÓN DE DEPENDENCIAS CONDICIONAL (Principio Abierto/Cerrado - OCP)
if (defaultMode.Equals("Connected", StringComparison.OrdinalIgnoreCase))
{
    // Modo Conectado (EF Core): Vida de servicio Scoped (una instancia por cada petición HTTP)
    builder.Services.AddScoped<IDataRepository, ConnectedEfRepository>();
    Console.WriteLine("[CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Connected (EF Core / SQL Server)");
}
else
{
    // Modo Desconectado (DataSet): Vida de servicio Singleton (instancia única persistente en memoria)
    builder.Services.AddSingleton<IDataRepository, DisconnectedDataSetRepository>();
    Console.WriteLine("[CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Disconnected (DataSet en memoria)");
}
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtOptions>();
var key = Encoding.UTF8.GetBytes(jwtSettings?.SecretKey ?? "Clave_Por_Defecto_Super_Segura_2026");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Desactivado para pruebas en localhost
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


// Registrar el servicio de importación CSV
builder.Services.AddScoped<CsvImportService>();

builder.Services.AddControllers();

var app = builder.Build();

// 5. ACTIVAR MIDDLEWARES DE SEGURIDAD (¡El orden importa!)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ... dentro de builder.Services ...

builder.Services.AddHttpClient<McpRouterService>()
    .AddPolicyHandler(GetRetryPolicy());

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError() // Captura errores de red y códigos 5xx (como 503)
        .OrResult(msg => (int)msg.StatusCode == 503) // Asegura capturar explícitamente el 503
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            onRetry: (outcome, timespan, retryCount, context) =>
            {
                Console.WriteLine($"[WARNING] Gemini devolvió un error temporal ({outcome.Result?.StatusCode}). Reintento {retryCount} en {timespan.TotalSeconds} segundos...");
            }
        );
}