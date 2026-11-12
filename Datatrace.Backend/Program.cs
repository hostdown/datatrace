var builder = WebApplication.CreateBuilder(args);

// 1. Registrar el soporte para controladores de API REST
builder.Services.AddControllers();

var app = builder.Build();

// Comentamos la redirección HTTPS para usar HTTP en el puerto 5000 sin avisos
// app.UseHttpsRedirection();

app.UseAuthorization();

// 2. Mapear las rutas de nuestros controladores (como api/mcp/query)
app.MapControllers();

app.Run();