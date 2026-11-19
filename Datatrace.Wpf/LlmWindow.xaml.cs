using System;
using System.Windows;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf;

public partial class LlmWindow : Window
{
    private readonly ApiService _apiService;

    public LlmWindow(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    private async void SendPromptButton_Click(object sender, RoutedEventArgs e)
    {
        var prompt = PromptTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            LlmStatusTextBlock.Text = "Escribe primero una pregunta antes de enviar.";
            return;
        }

        SendPromptButton.IsEnabled = false;
        LlmStatusTextBlock.Text = "Procesando consulta con el enrutador MCP / LLM...";

        try
        {
            var (success, answer, info) = await _apiService.PostMcpQueryAsync(prompt);

            if (ResponseTextBox.Text.StartsWith("Escribe una pregunta arriba"))
                ResponseTextBox.Clear();

            ResponseTextBox.AppendText($"[TÚ]: {prompt}\n\n");
            ResponseTextBox.AppendText($"[IA - {info}]:\n{answer}\n");
            ResponseTextBox.AppendText("------------------------------------------------------------\n\n");
            ResponseTextBox.ScrollToEnd();

            PromptTextBox.Clear();
            LlmStatusTextBlock.Text = success
                ? $"Consulta completada ({info})."
                : $"Aviso del servidor ({info}).";
        }
        catch (Exception ex)
        {
            LlmStatusTextBlock.Text = $"Error al consultar el LLM: {ex.Message}";
        }
        finally
        {
            SendPromptButton.IsEnabled = true;
        }
    }

    private void ClearChatButton_Click(object sender, RoutedEventArgs e)
    {
        ResponseTextBox.Clear();
        LlmStatusTextBlock.Text = "Historial limpiado.";
    }
}