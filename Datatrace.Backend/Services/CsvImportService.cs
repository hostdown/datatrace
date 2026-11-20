using System.Globalization;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;

namespace Datatrace.Backend.Services
{
    public class ActivePersistenceState
    {
        public string CurrentMode { get; set; }
        public ActivePersistenceState(string initialMode) => CurrentMode = initialMode;
    }

    public class CsvImportService
    {
        private readonly IDataRepository _repository;

        public CsvImportService(IDataRepository repository)
        {
            _repository = repository;
        }

        public Task<int> ImportFromStreamAsync(Stream csvStream)
            => ImportFromStreamAsync(csvStream, _repository);

        public async Task<int> ImportFromStreamAsync(Stream csvStream, IDataRepository targetRepository)
        {
            var itemsToImport = new List<TaskTelemetry>();

            using (var reader = new StreamReader(csvStream, leaveOpen: true))
            {
                string? headerLine = await reader.ReadLineAsync();
                if (headerLine == null)
                    return 0;

                string? line;
                int lineNumber = 1;

                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNumber++;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var fields = line.Split(',');
                    if (fields.Length < 13)
                    {
                        Console.WriteLine($"[CSV PARSER WARNING] Fila {lineNumber} omitida por columnas insuficientes.");
                        continue;
                    }

                    try
                    {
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
                        Console.WriteLine($"[CSV PARSER ERROR] Fila {lineNumber}: {ex.Message}");
                    }
                }
            }

            if (itemsToImport.Count > 0)
            {
                await targetRepository.ImportBatchAsync(itemsToImport);
            }

            return itemsToImport.Count;
        }
    }
}