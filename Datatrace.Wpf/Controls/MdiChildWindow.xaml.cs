using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Datatrace.Wpf.Controls;

public partial class MdiChildWindow : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(MdiChildWindow), new PropertyMetadata("Ventana"));

    public static readonly DependencyProperty WindowContentProperty =
        DependencyProperty.Register(nameof(WindowContent), typeof(object), typeof(MdiChildWindow), new PropertyMetadata(null));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public object? WindowContent
    {
        get => GetValue(WindowContentProperty);
        set => SetValue(WindowContentProperty, value);
    }

    public event EventHandler? CloseRequested;
    public event EventHandler? Activated;

    private bool _isDragging;
    private Point _dragStartPoint;
    private double _initialLeft;
    private double _initialTop;

    public MdiChildWindow()
    {
        InitializeComponent();
    }

    private void Root_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
        if (Parent is not Canvas canvas) return;

        _isDragging = true;
        _dragStartPoint = e.GetPosition(canvas);
        _initialLeft = Canvas.GetLeft(this);
        _initialTop = Canvas.GetTop(this);
        if (double.IsNaN(_initialLeft)) _initialLeft = 0;
        if (double.IsNaN(_initialTop)) _initialTop = 0;

        TitleBar.CaptureMouse();
    }

    private void TitleBar_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || Parent is not Canvas canvas) return;

        var current = e.GetPosition(canvas);
        double newLeft = Math.Max(0, _initialLeft + (current.X - _dragStartPoint.X));
        double newTop = Math.Max(0, _initialTop + (current.Y - _dragStartPoint.Y));

        Canvas.SetLeft(this, newLeft);
        Canvas.SetTop(this, newTop);
    }

    private void TitleBar_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        TitleBar.ReleaseMouseCapture();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}