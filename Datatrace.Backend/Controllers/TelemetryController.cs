using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Datatrace.Backend.Services;
using Datatrace.Shared.Repositories;
using Datatrace.Shared.Models;

namespace Datatrace.Backend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]

    public class TelemetryController : ControllerBase
    {
        private readonly CsvImportService _csvImportService;
        private readonly IDataRepository _repository;

        // Inyección de dependencias del servicio de importación y el repositorio activo
        public TelemetryController(CsvImportService csvImportService, IDataRepository repository)
        {
            _csvImportService = csvImportService;
            _repository = repository;
        }

        /// <summary>
        /// Endpoint HTTP POST para subir e importar un archivo CSV de telemetría.
        /// URL: POST /api/telemetry/upload-csv
        /// </summary>
        [HttpPost("upload-csv")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            // 1. Validación básica de presencia del archivo
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { Message = "Debe proporcionar un archivo CSV válido y no vacío." });
            }

            // 2. Validación de extensión del archivo
            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { Message = "El archivo subido debe tener extensión .csv." });
            }

            try
            {
                // 3. Abrir el flujo de lectura del archivo subido sin guardarlo en disco
                using var stream = file.OpenReadStream();

                // 4. Invocar el servicio de importación masiva
                int importedCount = await _csvImportService.ImportFromStreamAsync(stream);

                return Ok(new
                {
                    Success = true,
                    ImportedRecords = importedCount,
                    PersistenceMode = _repository.PersistenceModeName,
                    Message = $"Se han importado exitosamente {importedCount} registros de telemetría."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error interno al procesar el archivo CSV: {ex.Message}" });
            }
        }

        /// <summary>
        /// Endpoint HTTP GET para obtener todos los registros de telemetría guardados.
        /// URL: GET /api/telemetry
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var data = await _repository.GetAllAsync();
            return Ok(new
            {
                PersistenceMode = _repository.PersistenceModeName,
                TotalRecords = data.Count(),
                Data = data
            });
        }

        /// <summary>
        /// Endpoint HTTP GET para consultar un registro individual por su ID.
        /// URL: GET /api/telemetry/{id}
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _repository.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { Message = $"No se encontró ningún registro de telemetría con ID {id}." });
            }

            return Ok(item);
        }
    }
}