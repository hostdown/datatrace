using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Datatrace.Backend.Services;
using Datatrace.Shared.DTOs;

namespace Datatrace.Backend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class McpController : ControllerBase
    {
        private readonly McpRouterService _mcpRouterService;

        public McpController(McpRouterService mcpRouterService)
        {
            _mcpRouterService = mcpRouterService;
        }

        [HttpPost("query")]
        public async Task<ActionResult<McpQueryResponse>> ExecuteQuery([FromBody] McpQueryRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new McpQueryResponse
                {
                    Success = false,
                    Error = "El texto de la consulta está vacío."
                });
            }

            var result = await _mcpRouterService.ProcessPromptAsync(request.Prompt, request.RoutingMode);
            return Ok(result);  
        }
    }
}