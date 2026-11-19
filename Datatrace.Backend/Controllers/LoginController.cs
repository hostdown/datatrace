using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Datatrace.Shared.Models;
using Datatrace.Backend.Services;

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

        [HttpPost]
        [AllowAnonymous]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new LoginResponse
                {
                    Success = false,
                    Message = "El usuario y la contraseña son obligatorios."
                });
            }

            // Desempaquetamos la tupla devuelta por el servicio de JWT
            var (tokenString, expirationTime) = _jwtTokenService.GenerateToken(request.Username);

            return Ok(new LoginResponse
            {
                Success = true,
                Token = tokenString,
                Message = $"¡Bienvenido, {request.Username}! Autenticación JWT generada con éxito.",
                Expiration = expirationTime
            });
        }
    }
}