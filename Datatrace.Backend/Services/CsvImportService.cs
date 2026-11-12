using System.Globalization;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;

namespace Datatrace.Backend.Services
{
    /// <summary>
    /// Servicio encargado de parsear archivos CSV de telemetría e insertarlos
    /// en lote mediante el repositorio de datos activo (Principio OCP).
    /// </summary>
    public class CsvImportService
    {
        private readonly IDataRepository _repository;

        public CsvImportService(IDataRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Lee un Stream de datos en formato CSV, convierte cada fila en un objeto TaskTelemetry
        /// y realiza la inserción masiva en el repositorio.
        /// </summary>
        /// <param name="csvStream">Flujo de lectura del archivo CSV (desde archivo local o subida por API).</param>
        /// <returns>El número total de registros importados con éxito.</returns>
        public async Task<int> ImportFromStreamAsync(Stream csvStream)
        {
            var itemsToImport = new List<TaskTelemetry>();

            using (var reader = new StreamReader(csvStream))
            {
                // 1. Leer la primera línea (cabecera del CSV) para omitirla
                string? headerLine = await reader.ReadLineAsync();
                if (headerLine == null)
                {
                    return 0; // El archivo está vacío
                }

                string? line;
                int lineNumber = 1;

                // 2. Procesar el archivo línea por línea de forma asíncrona
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNumber++;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var fields = line.Split(',');

                    // Validar que la fila contenga al menos los 13 campos requeridos
                    if (fields.Length < 13)
                    {
                        Console.WriteLine($"[CSV PARSER WARNING] Fila {lineNumber} omitida por columnas insuficientes.");
                        continue;
                    }

                    try
                    {
                        // 3. Mapeo de campos convirtiendo tipos con CultureInfo.InvariantCulture (para evitar fallos con los puntos decimales)
                        var item = new TaskTelemetry
                        {
                            TaskId = fields[0].Trim(),
                            ClusterNode = fields[1].Trim(),
                            Namespace = fields[2].Trim(),
                            ContainerImage = fields[3].Trim(),
                            Timestamp = DateTime.Parse(fields[4].Trim(), CultureInfo.InvariantCulture),
                            ExecutionTimeSeconds = double.Parse(fields[5].Trim(), CultureInfo.InvariantCulture),
                            CpuLimitVCpu = double.Parse(fields[6].Trim(), CultureInfo.InvariantCulture),
                            CpuUsagePct = double.Parse(fields[7].Trim(), CultureInfo.InvariantCulture),
                            RamLimitMb = double.Parse(fields[8].Trim(), CultureInfo.InvariantCulture),
                            RamUsageMb = double.Parse(fields[9].Trim(), CultureInfo.InvariantCulture),
                            RamUsagePct = double.Parse(fields[10].Trim(), CultureInfo.InvariantCulture),
                            Status = fields[11].Trim(),
                            ExitCode = int.Parse(fields[12].Trim(), CultureInfo.InvariantCulture)
                        };

                        itemsToImport.Add(item);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[CSV PARSER ERROR] Error al parsear la fila {lineNumber}: {ex.Message}");
                    }
                }
            }

            // 4. Si se parsearon registros válidos, los insertamos masivamente en el repositorio activo
            if (itemsToImport.Count > 0)
            {
                await _repository.ImportBatchAsync(itemsToImport);
            }

            return itemsToImport.Count;
        }
    }
}