using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Datatrace.Backend.Repositories;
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
        private readonly ConnectedEfRepository _dbRepository;
        private readonly DisconnectedDataSetRepository _memoryRepository;
        private readonly ActivePersistenceState _persistenceState;

        public TelemetryController(
            CsvImportService csvImportService,
            IDataRepository repository,
            ConnectedEfRepository dbRepository,
            DisconnectedDataSetRepository memoryRepository,
            ActivePersistenceState persistenceState)
        {
            _csvImportService = csvImportService;
            _repository = repository;
            _dbRepository = dbRepository;
            _memoryRepository = memoryRepository;
            _persistenceState = persistenceState;
        }

        [HttpPost("mode")]
        public IActionResult SetPersistenceMode([FromBody] PersistenceModeRequest request)
        {
            if (request == null ||
                (!request.Mode.Equals("Connected", StringComparison.OrdinalIgnoreCase) &&
                 !request.Mode.Equals("Disconnected", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(new { Message = "El modo debe ser 'Connected' (Base de Datos) o 'Disconnected' (Memoria)." });
            }

            _persistenceState.CurrentMode = request.Mode.Equals("Connected", StringComparison.OrdinalIgnoreCase)
                ? "Connected"
                : "Disconnected";

            return Ok(new
            {
                Success = true,
                PersistenceMode = _persistenceState.CurrentMode,
                Message = $"Persistencia cambiada a {_persistenceState.CurrentMode}."
            });
        }

        [HttpPost("upload-csv")]
        public async Task<IActionResult> UploadCsv(IFormFile file, [FromQuery] string? target = null)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { Message = "Debe proporcionar un archivo CSV válido y no vacío." });

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Message = "El archivo subido debe tener extensión .csv." });

            try
            {
                using var memStream = new MemoryStream();
                await file.CopyToAsync(memStream);
                memStream.Position = 0;

                int importedCount;
                string destinationLabel;

                if (!string.IsNullOrWhiteSpace(target) && target.Equals("Memory", StringComparison.OrdinalIgnoreCase))
                {
                    importedCount = await _csvImportService.ImportFromStreamAsync(memStream, _memoryRepository);
                    destinationLabel = "Memoria (Disconnected DataSet)";
                }
                else if (!string.IsNullOrWhiteSpace(target) && target.Equals("Database", StringComparison.OrdinalIgnoreCase))
                {
                    importedCount = await _csvImportService.ImportFromStreamAsync(memStream, _dbRepository);
                    destinationLabel = "Base de Datos (Connected EF Core)";
                }
                else if (!string.IsNullOrWhiteSpace(target) && target.Equals("Both", StringComparison.OrdinalIgnoreCase))
                {
                    importedCount = await _csvImportService.ImportFromStreamAsync(memStream, _memoryRepository);
                    memStream.Position = 0;
                    await _csvImportService.ImportFromStreamAsync(memStream, _dbRepository);
                    destinationLabel = "Memoria y Base de Datos";
                }
                else
                {
                    importedCount = await _csvImportService.ImportFromStreamAsync(memStream, _repository);
                    destinationLabel = _repository.PersistenceModeName;
                }

                return Ok(new
                {
                    Success = true,
                    ImportedRecords = importedCount,
                    PersistenceMode = destinationLabel,
                    Message = $"Importados {importedCount} registros en {destinationLabel}."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error interno al procesar el archivo CSV: {ex.Message}" });
            }
        }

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

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var allRecords = await _repository.GetAllAsync();
            var record = allRecords.FirstOrDefault(r => r.Id == id);
            if (record == null) return NotFound(new { message = $"Registro con ID {id} no encontrado." });
            return Ok(record);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TaskTelemetry newRecord)
        {
            if (newRecord == null) return BadRequest("Datos de telemetría inválidos.");

            await _repository.AddAsync(newRecord);
            return Ok(new { success = true, message = "Registro creado con éxito.", data = newRecord });
        }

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
            existing.Timestamp = updatedRecord.Timestamp;
            existing.ExecutionTimeSeconds = updatedRecord.ExecutionTimeSeconds;
            existing.CpuLimitVCpu = updatedRecord.CpuLimitVCpu;
            existing.CpuUsagePct = updatedRecord.CpuUsagePct;
            existing.RamLimitMb = updatedRecord.RamLimitMb;
            existing.RamUsageMb = updatedRecord.RamUsageMb;
            existing.RamUsagePct = updatedRecord.RamUsagePct;
            existing.Status = updatedRecord.Status;
            existing.ExitCode = updatedRecord.ExitCode;

            await _repository.UpdateAsync(existing);
            return Ok(new { success = true, message = $"Registro ID {id} actualizado con éxito." });
        }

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

    public class PersistenceModeRequest
    {
        public string Mode { get; set; } = string.Empty;
    }
}