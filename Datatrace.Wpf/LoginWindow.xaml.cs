using System;
using System.Windows;
using Datatrace.Wpf.Services;

namespace Datatrace.Wpf;

public partial class LoginWindow : Window
{
    private readonly ApiService _apiService = new("http://localhost:5000");

    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        LoginButton.IsEnabled = false;
        StatusTextBlock.Text = "Autenticando en http://localhost:5000...";

        try
        {
            var username = UsernameTextBox.Text.Trim();
            var password = PasswordBox.Password;

            var (authenticated, detail) = await _apiService.LoginAsync(username, password);
            if (!authenticated)
            {
                StatusTextBlock.Text = detail;
                return;
            }

            var mainWindow = new MainWindow(_apiService);
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error de conexión: {ex.Message}";
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }
}