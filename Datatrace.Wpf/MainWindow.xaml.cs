using System;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Datatrace.Wpf.Models;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf;

public partial class MainWindow : Window
{
    private readonly ApiService _apiService = new("http://localhost:5000");
    private bool _isAuthenticated;
    private bool _isLlmConnected = true;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void UpdateControlsState()
    {
        CreateButton.IsEnabled = _isAuthenticated;
        ReadButton.IsEnabled = _isAuthenticated;
        UpdateButton.IsEnabled = _isAuthenticated;
        DeleteButton.IsEnabled = _isAuthenticated;
        UploadCsvButton.IsEnabled = _isAuthenticated;
        OpenLlmWindowButton.IsEnabled = _isAuthenticated && _isLlmConnected;
    }

    private void ToggleLlmButton_Click(object sender, RoutedEventArgs e)
    {
        _isLlmConnected = !_isLlmConnected;

        if (_isLlmConnected)
        {
            ToggleLlmButton.Content = "● LLM: Conectado";
            ToggleLlmButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7"));
            ToggleLlmButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#166534"));
            ToggleLlmButton.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"));
            StatusTextBlock.Text = "Módulo LLM conectado y disponible.";
        }
        else
        {
            ToggleLlmButton.Content = "● LLM: Desconectado";
            ToggleLlmButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
            ToggleLlmButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
            ToggleLlmButton.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"));
            StatusTextBlock.Text = "Módulo LLM desconectado manualmente.";
        }

        UpdateControlsState();
    }

    private void OpenLlmWindowButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_isLlmConnected)
        {
            StatusTextBlock.Text = "Conecta primero el botón LLM de la esquina superior derecha.";
            return;
        }

        var llmWindow = new LlmWindow(_apiService)
        {
            Owner = this
        };
        llmWindow.Show();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        LoginButton.IsEnabled = false;
        StatusTextBlock.Text = "Autenticando contra http://localhost:5000...";

        try
        {
            var username = UsernameTextBox.Text.Trim();
            var password = PasswordBox.Password;

            var (authenticated, detail) = await _apiService.LoginAsync(username, password);
            _isAuthenticated = authenticated;
            UpdateControlsState();

            if (!authenticated)
            {
                StatusTextBlock.Text = $"Login rechazado -> {detail}";
                return;
            }

            StatusTextBlock.Text = detail;
            await LoadTelemetryAsync();
        }
        catch (Exception ex)
        {
            _isAuthenticated = false;
            UpdateControlsState();
            StatusTextBlock.Text = $"Error de conexión: {ex.Message}";
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }

    private void TelemetryDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TelemetryDataGrid.SelectedItem is TelemetryItem selected)
        {
            TaskIdTextBox.Text = selected.TaskId;
            NamespaceTextBox.Text = selected.Namespace;
            CpuTextBox.Text = selected.CpuUsagePct.ToString(CultureInfo.InvariantCulture);
            StatusInputTextBox.Text = selected.Status;
        }
    }

    // C - CREAR REGISTRO (POST /api/telemetry)
    private async void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        CreateButton.IsEnabled = false;
        StatusTextBlock.Text = "Creando nuevo registro en el servidor...";

        try
        {
            double.TryParse(CpuTextBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var cpu);

            var newItem = new TelemetryItem
            {
                TaskId = string.IsNullOrWhiteSpace(TaskIdTextBox.Text) ? $"task-{DateTime.Now:HHmmss}" : TaskIdTextBox.Text.Trim(),
                ClusterNode = "node-local-01",
                Namespace = string.IsNullOrWhiteSpace(NamespaceTextBox.Text) ? "production" : NamespaceTextBox.Text.Trim(),
                ContainerImage = "nginx:latest",
                Timestamp = DateTime.UtcNow,
                ExecutionTimeSeconds = 12.4,
                CpuLimitVCpu = 1.0,
                CpuUsagePct = cpu > 0 ? cpu : 34.5,
                RamLimitMb = 512,
                RamUsageMb = 180,
                RamUsagePct = 35.1,
                Status = string.IsNullOrWhiteSpace(StatusInputTextBox.Text) ? "Finished" : StatusInputTextBox.Text.Trim(),
                ExitCode = 0
            };

            await _apiService.PostAsync<TelemetryItem, object>("api/telemetry", newItem);
            await LoadTelemetryAsync();
            StatusTextBlock.Text = $"Registro '{newItem.TaskId}' creado correctamente.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error al crear registro: {ex.Message}";
        }
        finally
        {
            CreateButton.IsEnabled = true;
        }
    }

    // R - LEER REGISTRO SELECCIONADO POR ID (GET /api/telemetry/{id})
    private async void ReadButton_Click(object sender, RoutedEventArgs e)
    {
        if (TelemetryDataGrid.SelectedItem is not TelemetryItem selected)
        {
            StatusTextBlock.Text = "Selecciona primero una fila de la tabla para leer su detalle completo.";
            return;
        }

        ReadButton.IsEnabled = false;

        try
        {
            var record = await _apiService.GetAsync<TelemetryItem>($"api/telemetry/{selected.Id}");
            if (record == null)
            {
                StatusTextBlock.Text = $"No se encontró el registro con ID {selected.Id}.";
                return;
            }

            var fullDetail =
                $"1. ID: {record.Id}\n" +
                $"2. TaskID: {record.TaskId}\n" +
                $"3. ClusterNode: {record.ClusterNode}\n" +
                $"4. Namespace: {record.Namespace}\n" +
                $"5. ContainerImage: {record.ContainerImage}\n" +
                $"6. Timestamp: {record.Timestamp:yyyy-MM-dd HH:mm:ss}\n" +
                $"7. ExecutionTimeSeconds: {record.ExecutionTimeSeconds}\n" +
                $"8. CPULimitvCPU: {record.CpuLimitVCpu}\n" +
                $"9. CPUUsagePct: {record.CpuUsagePct}%\n" +
                $"10. RAMLimitMB: {record.RamLimitMb}\n" +
                $"11. RAMUsageMB: {record.RamUsageMb}\n" +
                $"12. RAMUsagePct: {record.RamUsagePct}%\n" +
                $"13. Status: {record.Status}\n" +
                $"14. ExitCode: {record.ExitCode}";

            StatusTextBlock.Text = $"Leído desde servidor -> ID {record.Id}: {record.TaskId} ({record.Status})";
            MessageBox.Show(fullDetail, $"Detalle completo - Registro ID {record.Id}", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error al leer el registro ID {selected.Id}: {ex.Message}";
        }
        finally
        {
            ReadButton.IsEnabled = true;
        }
    }

    // U - MODIFICAR REGISTRO SELECCIONADO (PUT /api/telemetry/{id})
    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (TelemetryDataGrid.SelectedItem is not TelemetryItem selected)
        {
            StatusTextBlock.Text = "Selecciona primero una fila de la tabla para modificarla.";
            return;
        }

        UpdateButton.IsEnabled = false;

        try
        {
            if (!string.IsNullOrWhiteSpace(TaskIdTextBox.Text))
                selected.TaskId = TaskIdTextBox.Text.Trim();

            if (!string.IsNullOrWhiteSpace(NamespaceTextBox.Text))
                selected.Namespace = NamespaceTextBox.Text.Trim();

            if (double.TryParse(CpuTextBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var cpu))
                selected.CpuUsagePct = cpu;

            if (!string.IsNullOrWhiteSpace(StatusInputTextBox.Text))
                selected.Status = StatusInputTextBox.Text.Trim();

            await _apiService.PutAsync($"api/telemetry/{selected.Id}", selected);
            await LoadTelemetryAsync();
            StatusTextBlock.Text = $"Registro ID {selected.Id} modificado correctamente.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error al modificar registro ID {selected.Id}: {ex.Message}";
        }
        finally
        {
            UpdateButton.IsEnabled = true;
        }
    }

    // D - ELIMINAR REGISTRO SELECCIONADO (DELETE /api/telemetry/{id})
    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (TelemetryDataGrid.SelectedItem is not TelemetryItem selected)
        {
            StatusTextBlock.Text = "Selecciona primero una fila de la tabla para eliminarla.";
            return;
        }

        var confirm = MessageBox.Show(
            $"¿Seguro que quieres eliminar el registro ID {selected.Id} ({selected.TaskId})?",
            "Confirmar eliminación",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        DeleteButton.IsEnabled = false;

        try
        {
            await _apiService.DeleteAsync($"api/telemetry/{selected.Id}");
            await LoadTelemetryAsync();
            StatusTextBlock.Text = $"Registro ID {selected.Id} eliminado correctamente.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error al eliminar registro ID {selected.Id}: {ex.Message}";
        }
        finally
        {
            DeleteButton.IsEnabled = true;
        }
    }

    private async void UploadCsvButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar archivo CSV de telemetría",
            Filter = "Archivos CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        UploadCsvButton.IsEnabled = false;
        StatusTextBlock.Text = "Subiendo archivo CSV al servidor...";

        try
        {
            await _apiService.UploadCsvAsync(dialog.FileName);
            await LoadTelemetryAsync();
            StatusTextBlock.Text = $"CSV importado correctamente. {StatusTextBlock.Text}";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error al subir CSV: {ex.Message}";
        }
        finally
        {
            UploadCsvButton.IsEnabled = true;
        }
    }

    private async Task LoadTelemetryAsync()
    {
        var response = await _apiService.GetAsync<TelemetryListResponse>("api/telemetry");
        TelemetryDataGrid.ItemsSource = response?.Data;

        var total = response?.TotalRecords ?? 0;
        var mode = response?.PersistenceMode ?? "Desconocido";
        StatusTextBlock.Text = $"Conectado ({mode}). Registros en tabla: {total}.";
    }
}