using System.Data;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;

namespace Datatrace.Backend.Repositories
{
    public class DisconnectedDataSetRepository : IDataRepository
    {
        private readonly DataSet _dataSet;
        private readonly DataTable _table;
        private int _nextId = 1;
        private readonly object _lock = new();

        public string PersistenceModeName => "Disconnected (DataSet)";

        public DisconnectedDataSetRepository()
        {
            _dataSet = new DataSet("ClusterTelemetryDataSet");
            _table = new DataTable("TaskTelemetry");

            _table.Columns.Add("Id", typeof(int));
            _table.Columns.Add("TaskId", typeof(string));
            _table.Columns.Add("ClusterNode", typeof(string));
            _table.Columns.Add("Namespace", typeof(string));
            _table.Columns.Add("ContainerImage", typeof(string));
            _table.Columns.Add("Timestamp", typeof(DateTime));
            _table.Columns.Add("ExecutionTimeSeconds", typeof(double));
            _table.Columns.Add("CpuLimitVCpu", typeof(double));
            _table.Columns.Add("CpuUsagePct", typeof(double));
            _table.Columns.Add("RamLimitMb", typeof(double));
            _table.Columns.Add("RamUsageMb", typeof(double));
            _table.Columns.Add("RamUsagePct", typeof(double));
            _table.Columns.Add("Status", typeof(string));
            _table.Columns.Add("ExitCode", typeof(int));

            _table.PrimaryKey = new DataColumn[] { _table.Columns["Id"]! };

            _dataSet.Tables.Add(_table);
        }

        public Task<IEnumerable<TaskTelemetry>> GetAllAsync()
        {
            lock (_lock)
            {
                // LINQ to DataSet
                var list = _table.AsEnumerable()
                    .Select(MapRowToTaskTelemetry)
                    .ToList();

                return Task.FromResult<IEnumerable<TaskTelemetry>>(list);
            }
        }

        public Task<TaskTelemetry?> GetByIdAsync(int id)
        {
            lock (_lock)
            {
                DataRow? row = _table.Rows.Find(id);
                if (row == null) return Task.FromResult<TaskTelemetry?>(null);

                return Task.FromResult<TaskTelemetry?>(MapRowToTaskTelemetry(row));
            }
        }

        public Task AddAsync(TaskTelemetry telemetry)
        {
            lock (_lock)
            {
                if (telemetry.Id <= 0)
                {
                    telemetry.Id = _nextId++;
                }

                DataRow row = _table.NewRow();
                MapTaskTelemetryToRow(telemetry, row);
                _table.Rows.Add(row);

                _dataSet.AcceptChanges();
                return Task.CompletedTask;
            }
        }

        public Task UpdateAsync(TaskTelemetry telemetry)
        {
            lock (_lock)
            {
                DataRow? row = _table.Rows.Find(telemetry.Id);
                if (row != null)
                {
                    row.BeginEdit();
                    MapTaskTelemetryToRow(telemetry, row);
                    row.EndEdit();

                    _dataSet.AcceptChanges();
                }
                return Task.CompletedTask;
            }
        }

        public Task DeleteAsync(int id)
        {
            lock (_lock)
            {
                DataRow? row = _table.Rows.Find(id);
                if (row != null)
                {
                    row.Delete();
                    _dataSet.AcceptChanges();
                }
                return Task.CompletedTask;
            }
        }

        public Task ImportBatchAsync(IEnumerable<TaskTelemetry> items)
        {
            lock (_lock)
            {
                // Optimización de carga masiva en el DataTable
                _table.BeginLoadData();

                foreach (var item in items)
                {
                    if (item.Id <= 0)
                    {
                        item.Id = _nextId++;
                    }
                    DataRow row = _table.NewRow();
                    MapTaskTelemetryToRow(item, row);
                    _table.Rows.Add(row);
                }

                _table.EndLoadData();
                _dataSet.AcceptChanges();

                return Task.CompletedTask;
            }
        }

        private static TaskTelemetry MapRowToTaskTelemetry(DataRow row)
        {
            return new TaskTelemetry
            {
                Id = row.Field<int>("Id"),
                TaskId = row.Field<string>("TaskId") ?? string.Empty,
                ClusterNode = row.Field<string>("ClusterNode") ?? string.Empty,
                Namespace = row.Field<string>("Namespace") ?? string.Empty,
                ContainerImage = row.Field<string>("ContainerImage") ?? string.Empty,
                Timestamp = row.Field<DateTime>("Timestamp"),
                ExecutionTimeSeconds = row.Field<double>("ExecutionTimeSeconds"),
                CpuLimitVCpu = row.Field<double>("CpuLimitVCpu"),
                CpuUsagePct = row.Field<double>("CpuUsagePct"),
                RamLimitMb = row.Field<double>("RamLimitMb"),
                RamUsageMb = row.Field<double>("RamUsageMb"),
                RamUsagePct = row.Field<double>("RamUsagePct"),
                Status = row.Field<string>("Status") ?? string.Empty,
                ExitCode = row.Field<int>("ExitCode")
            };
        }

        private static void MapTaskTelemetryToRow(TaskTelemetry telemetry, DataRow row)
        {
            row["Id"] = telemetry.Id;
            row["TaskId"] = telemetry.TaskId;
            row["ClusterNode"] = telemetry.ClusterNode;
            row["Namespace"] = telemetry.Namespace;
            row["ContainerImage"] = telemetry.ContainerImage;
            row["Timestamp"] = telemetry.Timestamp;
            row["ExecutionTimeSeconds"] = telemetry.ExecutionTimeSeconds;
            row["CpuLimitVCpu"] = telemetry.CpuLimitVCpu;
            row["CpuUsagePct"] = telemetry.CpuUsagePct;
            row["RamLimitMb"] = telemetry.RamLimitMb;
            row["RamUsageMb"] = telemetry.RamUsageMb;
            row["RamUsagePct"] = telemetry.RamUsagePct;
            row["Status"] = telemetry.Status;
            row["ExitCode"] = telemetry.ExitCode;
        }
    }
}