using System;
using System.Windows;
using System.Windows.Controls;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf.Views;

public partial class McpView : UserControl
{
    private readonly ApiService _apiService;

    public McpView(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    private async void SendPromptButton_Click(object sender, RoutedEventArgs e)
    {
        var prompt = PromptTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            McpStatusTextBlock.Text = "Escribe una pregunta antes de enviar.";
            return;
        }

        SendPromptButton.IsEnabled = false;
        McpStatusTextBlock.Text = "Procesando consulta en el servidor MCP...";

        try
        {
            var (success, answer, info) = await _apiService.PostMcpQueryAsync(prompt);
            ResponseTextBox.AppendText($"[TÚ]: {prompt}\n\n");
            ResponseTextBox.AppendText($"[IA - {info}]:\n{answer}\n");
            ResponseTextBox.AppendText("------------------------------------------------------------\n\n");
            ResponseTextBox.ScrollToEnd();

            PromptTextBox.Clear();
            McpStatusTextBlock.Text = success ? $"Respuesta recibida ({info})." : $"Aviso ({info}).";
        }
        catch (Exception ex)
        {
            McpStatusTextBlock.Text = $"Error al consultar MCP: {ex.Message}";
        }
        finally
        {
            SendPromptButton.IsEnabled = true;
        }
    }

    private void ClearChatButton_Click(object sender, RoutedEventArgs e)
    {
        ResponseTextBox.Clear();
        McpStatusTextBlock.Text = "Historial limpiado.";
    }
}