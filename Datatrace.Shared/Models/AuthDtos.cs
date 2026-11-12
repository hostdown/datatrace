namespace Datatrace.Shared.Models
{
    /// <summary>
    /// Solicitud enviada por el cliente para autenticarse.
    /// </summary>
    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Respuesta devuelta por el Backend tras un login exitoso o fallido.
    /// </summary>
    public class LoginResponse
    {
        public bool Success { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime Expiration { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Mapea la configuración de la clave secreta y emisor desde appsettings.json.
    /// </summary>
    public class JwtOptions
    {
        public string SecretKey { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int ExpiryInMinutes { get; set; } = 60;
    }
}