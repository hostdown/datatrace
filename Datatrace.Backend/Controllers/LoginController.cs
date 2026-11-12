using Microsoft.AspNetCore.Mvc;
using Datatrace.Backend.Services;
using Datatrace.Shared.Models;

namespace Datatrace.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginController : ControllerBase
    {
        private readonly JwtTokenService _jwtTokenService;

        public LoginController(JwtTokenService jwtTokenService)
        {
            _jwtTokenService = jwtTokenService;
        }

        /// <summary>
        /// Endpoint HTTP POST para autenticar un usuario y obtener su token JWT.
        /// URL: POST /api/login
        /// </summary>
        [HttpPost]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new LoginResponse 
                { 
                    Success = false, 
                    Message = "Debe proporcionar usuario y contraseña." 
                });
            }

            // Validación de credenciales de demostración (ampliable a base de datos)
            if (request.Username == "admin" && request.Password == "admin123")
            {
                var (token, expiration) = _jwtTokenService.GenerateToken(request.Username);

                return Ok(new LoginResponse
                {
                    Success = true,
                    Token = token,
                    Expiration = expiration,
                    Message = "Autenticación exitosa. Token generado correctamente."
                });
            }

            return Unauthorized(new LoginResponse
            {
                Success = false,
                Message = "Usuario o contraseña incorrectos."
            });
        }
    }
}