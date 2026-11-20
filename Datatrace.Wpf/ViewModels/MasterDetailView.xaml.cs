using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Datatrace.Wpf.Models;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf.Views;

public partial class MasterDetailView : UserControl
{
    private readonly ApiService _apiService;
    private int? _selectedRecordId;

    public MasterDetailView(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
        ClearDetailForm();
        Loaded += async (_, _) => await LoadRecordsAsync();
    }

    public async Task LoadRecordsAsync()
    {
        try
        {
            var response = await _apiService.GetAsync<TelemetryListResponse>("api/telemetry");
            MasterDataGrid.ItemsSource = response?.Data;
            MasterStatusTextBlock.Text = $"Modo: {response?.PersistenceMode} | Registros: {response?.TotalRecords ?? 0}";
        }
        catch (Exception ex)
        {
            MasterStatusTextBlock.Text = $"Error al cargar datos: {ex.Message}";
        }
    }

    private void ClearDetailForm()
    {
        _selectedRecordId = null;
        DetailHeaderTextBlock.Text = "Vista Detail - Nuevo Registro";
        UpdateButton.IsEnabled = false;

        TaskIdBox.Text = $"task-{DateTime.Now:HHmmss}";
        ClusterNodeBox.Text = "node-local-01";
        NamespaceBox.Text = "production";
        ContainerImageBox.Text = "nginx:latest";
        TimestampBox.Text = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        ExecTimeBox.Text = "10.0";
        CpuLimitBox.Text = "1.0";
        CpuUsageBox.Text = "25.0";
        RamLimitBox.Text = "512";
        RamUsageMbBox.Text = "128";
        RamUsagePctBox.Text = "25.0";
        StatusBox.Text = "Finished";
        ExitCodeBox.Text = "0";
    }

    private void MasterDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MasterDataGrid.SelectedItem is not TelemetryItem item)
            return;

        _selectedRecordId = item.Id;
        DetailHeaderTextBlock.Text = $"Vista Detail - Editando ID #{item.Id}";
        UpdateButton.IsEnabled = true;

        TaskIdBox.Text = item.TaskId;
        ClusterNodeBox.Text = item.ClusterNode;
        NamespaceBox.Text = item.Namespace;
        ContainerImageBox.Text = item.ContainerImage;
        TimestampBox.Text = item.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
        ExecTimeBox.Text = item.ExecutionTimeSeconds.ToString(CultureInfo.InvariantCulture);
        CpuLimitBox.Text = item.CpuLimitVCpu.ToString(CultureInfo.InvariantCulture);
        CpuUsageBox.Text = item.CpuUsagePct.ToString(CultureInfo.InvariantCulture);
        RamLimitBox.Text = item.RamLimitMb.ToString(CultureInfo.InvariantCulture);
        RamUsageMbBox.Text = item.RamUsageMb.ToString(CultureInfo.InvariantCulture);
        RamUsagePctBox.Text = item.RamUsagePct.ToString(CultureInfo.InvariantCulture);
        StatusBox.Text = item.Status;
        ExitCodeBox.Text = item.ExitCode.ToString(CultureInfo.InvariantCulture);
    }

    private TelemetryItem BuildItemFromForm()
    {
        double ParseD(string text, double fallback) =>
            double.TryParse(text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : fallback;

        int ParseI(string text, int fallback) =>
            int.TryParse(text, out var v) ? v : fallback;

        var timestamp = DateTime.TryParse(TimestampBox.Text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
            ? dt.ToUniversalTime()
            : DateTime.UtcNow;

        return new TelemetryItem
        {
            Id = _selectedRecordId ?? 0,
            TaskId = TaskIdBox.Text.Trim(),
            ClusterNode = ClusterNodeBox.Text.Trim(),
            Namespace = NamespaceBox.Text.Trim(),
            ContainerImage = ContainerImageBox.Text.Trim(),
            Timestamp = timestamp,
            ExecutionTimeSeconds = ParseD(ExecTimeBox.Text, 0),
            CpuLimitVCpu = ParseD(CpuLimitBox.Text, 1),
            CpuUsagePct = ParseD(CpuUsageBox.Text, 0),
            RamLimitMb = ParseD(RamLimitBox.Text, 512),
            RamUsageMb = ParseD(RamUsageMbBox.Text, 0),
            RamUsagePct = ParseD(RamUsagePctBox.Text, 0),
            Status = StatusBox.Text.Trim(),
            ExitCode = ParseI(ExitCodeBox.Text, 0)
        };
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadRecordsAsync();
    }

    private void NewRecordButton_Click(object sender, RoutedEventArgs e)
    {
        MasterDataGrid.SelectedItem = null;
        ClearDetailForm();
    }

    private async void InsertButton_Click(object sender, RoutedEventArgs e)
    {
        InsertButton.IsEnabled = false;
        try
        {
            var newItem = BuildItemFromForm();
            await _apiService.PostAsync<TelemetryItem, object>("api/telemetry", newItem);
            await LoadRecordsAsync();
            MasterStatusTextBlock.Text = $"Registro '{newItem.TaskId}' insertado correctamente.";
        }
        catch (Exception ex)
        {
            MasterStatusTextBlock.Text = $"Error al insertar: {ex.Message}";
        }
        finally
        {
            InsertButton.IsEnabled = true;
        }
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecordId == null) return;

        UpdateButton.IsEnabled = false;
        try
        {
            var updated = BuildItemFromForm();
            await _apiService.PutAsync($"api/telemetry/{_selectedRecordId.Value}", updated);
            await LoadRecordsAsync();
            MasterStatusTextBlock.Text = $"Registro ID {_selectedRecordId.Value} actualizado.";
        }
        catch (Exception ex)
        {
            MasterStatusTextBlock.Text = $"Error al actualizar: {ex.Message}";
        }
        finally
        {
            UpdateButton.IsEnabled = true;
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (MasterDataGrid.SelectedItem is not TelemetryItem selected)
        {
            MasterStatusTextBlock.Text = "Selecciona una fila en Master para eliminarla.";
            return;
        }

        DeleteButton.IsEnabled = false;
        try
        {
            await _apiService.DeleteAsync($"api/telemetry/{selected.Id}");
            ClearDetailForm();
            await LoadRecordsAsync();
            MasterStatusTextBlock.Text = $"Registro ID {selected.Id} eliminado.";
        }
        catch (Exception ex)
        {
            MasterStatusTextBlock.Text = $"Error al eliminar: {ex.Message}";
        }
        finally
        {
            DeleteButton.IsEnabled = true;
        }
    }
}