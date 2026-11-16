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

        // GET /api/telemetry/{id} - Leer un registro por ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var allRecords = await _repository.GetAllAsync();
            var record = allRecords.FirstOrDefault(r => r.Id == id);
            if (record == null) return NotFound(new { message = $"Registro con ID {id} no encontrado." });
            return Ok(record);
        }
        // POST /api/telemetry - Crear un nuevo registro
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TaskTelemetry newRecord)
        {
            if (newRecord == null) return BadRequest("Datos de telemetría inválidos.");
            
            await _repository.AddAsync(newRecord);
            return Ok(new { success = true, message = "Registro creado con éxito.", data = newRecord });
        }

        // PUT /api/telemetry/{id} - Actualizar un registro existente
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] TaskTelemetry updatedRecord)
        {
            var allRecords = await _repository.GetAllAsync();
            var existing = allRecords.FirstOrDefault(r => r.Id == id);
            if (existing == null) return NotFound(new { message = $"Registro con ID {id} no encontrado." });

            existing.TaskId = updatedRecord.TaskId;
            existing.ClusterNode = updatedRecord.ClusterNode;
            existing.Namespace = updatedRecord.Namespace;
            existing.ContainerImage = updatedRecord.ContainerImage;
            existing.CpuUsagePct = updatedRecord.CpuUsagePct;
            existing.RamUsagePct = updatedRecord.RamUsagePct;
            existing.ExecutionTimeSeconds = updatedRecord.ExecutionTimeSeconds;
            existing.Status = updatedRecord.Status;
            existing.ExitCode = updatedRecord.ExitCode;

            await _repository.UpdateAsync(existing);
            return Ok(new { success = true, message = $"Registro ID {id} actualizado con éxito." });
        }

        // DELETE /api/telemetry/{id} - Eliminar un registro
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var allRecords = await _repository.GetAllAsync();
            var record = allRecords.FirstOrDefault(r => r.Id == id);
            if (record == null) return NotFound(new { message = $"Registro con ID {id} no encontrado." });

            await _repository.DeleteAsync(id);
            return Ok(new { success = true, message = $"Registro ID {id} eliminado con éxito." });
        }
    }
    
}