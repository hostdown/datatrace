using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Datatrace.Wpf.Controls;
using Datatrace.Wpf.Services;
using Datatrace.Wpf.Views;

namespace Datatrace.Wpf;

public partial class MainWindow : Window
{
    private readonly ApiService _apiService;
    private readonly List<MdiChildWindow> _openWindows = new();
    private int _zIndexCounter = 1;

    private MasterDetailView? _masterDetailView;
    private McpView? _mcpView;

    public MainWindow(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
        UserBadgeTextBlock.Text = $"Sesión JWT: {_apiService.CurrentUser}";

        Loaded += (_, _) => OpenMasterDetailWindow();
    }

    private void BringToFront(MdiChildWindow child)
    {
        _zIndexCounter++;
        Panel.SetZIndex(child, _zIndexCounter);
    }

    private void RegisterAndShowChild(MdiChildWindow child, double width, double height)
    {
        int offset = _openWindows.Count * 28;
        child.Width = width;
        child.Height = height;

        Canvas.SetLeft(child, 20 + offset);
        Canvas.SetTop(child, 20 + offset);

        child.Activated += (_, _) => BringToFront(child);
        child.CloseRequested += (_, _) =>
        {
            MdiCanvas.Children.Remove(child);
            _openWindows.Remove(child);
            if (child.WindowContent == _masterDetailView) _masterDetailView = null;
            if (child.WindowContent == _mcpView) _mcpView = null;
        };

        _openWindows.Add(child);
        MdiCanvas.Children.Add(child);
        BringToFront(child);
    }

    private void OpenConfig_Click(object sender, RoutedEventArgs e)
    {
        var existing = _openWindows.FirstOrDefault(w => w.WindowContent is ConfigView);
        if (existing != null)
        {
            BringToFront(existing);
            return;
        }

        var configView = new ConfigView(_apiService);
        configView.ConfigurationUpdated += async (_, msg) =>
        {
            GlobalStatusTextBlock.Text = msg;
            if (_masterDetailView != null)
                await _masterDetailView.LoadRecordsAsync();
        };

        var child = new MdiChildWindow
        {
            Title = "Configuración - Importar Datos de Kaggle",
            WindowContent = configView
        };

        RegisterAndShowChild(child, 520, 310);
    }

    private void OpenMasterDetail_Click(object sender, RoutedEventArgs e)
    {
        OpenMasterDetailWindow();
    }

    private void OpenMasterDetailWindow()
    {
        var existing = _openWindows.FirstOrDefault(w => w.WindowContent is MasterDetailView);
        if (existing != null)
        {
            BringToFront(existing);
            return;
        }

        _masterDetailView = new MasterDetailView(_apiService);
        var child = new MdiChildWindow
        {
            Title = "Telemetría - Vista Master / Detail",
            WindowContent = _masterDetailView
        };

        RegisterAndShowChild(child, 980, 520);
    }

    private void OpenMcp_Click(object sender, RoutedEventArgs e)
    {
        var existing = _openWindows.FirstOrDefault(w => w.WindowContent is McpView);
        if (existing != null)
        {
            BringToFront(existing);
            return;
        }

        _mcpView = new McpView(_apiService);
        var child = new MdiChildWindow
        {
            Title = "Pantalla MCP - Consultas en Lenguaje Natural",
            WindowContent = _mcpView
        };

        RegisterAndShowChild(child, 680, 460);
    }

    private void CascadeWindows_Click(object sender, RoutedEventArgs e)
    {
        for (int i = 0; i < _openWindows.Count; i++)
        {
            Canvas.SetLeft(_openWindows[i], 20 + i * 32);
            Canvas.SetTop(_openWindows[i], 20 + i * 32);
            BringToFront(_openWindows[i]);
        }
    }

    private void TileWindows_Click(object sender, RoutedEventArgs e)
    {
        if (_openWindows.Count == 0) return;

        double totalW = Math.Max(600, MdiCanvas.ActualWidth - 24);
        double totalH = Math.Max(400, MdiCanvas.ActualHeight - 24);
        double eachW = totalW / _openWindows.Count;

        for (int i = 0; i < _openWindows.Count; i++)
        {
            _openWindows[i].Width = Math.Max(320, eachW - 8);
            _openWindows[i].Height = totalH;
            Canvas.SetLeft(_openWindows[i], 12 + i * eachW);
            Canvas.SetTop(_openWindows[i], 12);
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        _apiService.ClearToken();
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}