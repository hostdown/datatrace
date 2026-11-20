using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf.Views;

public partial class ConfigView : UserControl
{
    private readonly ApiService _apiService;
    public event EventHandler<string>? ConfigurationUpdated;

    public ConfigView(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    private async void ImportCsvButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar archivo CSV de Kaggle",
            Filter = "Archivos CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        bool toMemory = TargetMemoryRadio.IsChecked == true;
        string target = toMemory ? "Memory" : "Database";
        string persistenceMode = toMemory ? "Disconnected" : "Connected";

        ImportCsvButton.IsEnabled = false;
        ConfigStatusTextBlock.Text = "Importando archivo CSV en el servidor...";

        try
        {
            var resultMessage = await _apiService.UploadCsvAsync(dialog.FileName, target);
            await _apiService.SetPersistenceModeAsync(persistenceMode);

            ConfigStatusTextBlock.Text = resultMessage;
            ConfigurationUpdated?.Invoke(this, resultMessage);
        }
        catch (Exception ex)
        {
            ConfigStatusTextBlock.Text = $"Error al importar CSV: {ex.Message}";
        }
        finally
        {
            ImportCsvButton.IsEnabled = true;
        }
    }
}