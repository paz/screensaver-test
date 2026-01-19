using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Saver.Core;
using Saver.Hosts;

namespace Saver.App;

public partial class SaverWindow
{
    private readonly AssetPlayer _player;
    private readonly CancellationTokenSource _cts = new();
    private Point _initialPosition;
    private bool _initializedMouse;
    private readonly DispatcherTimer _mouseInitTimer;

    public SaverWindow(AppSettings settings, WebViewEnvironmentProvider webViewEnvironmentProvider, System.Drawing.Rectangle bounds)
    {
        InitializeComponent();
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;

        _player = new AssetPlayer(HostRoot, settings, webViewEnvironmentProvider);
        _player.Initialize(AssetPlaybackMode.Saver);

        Loaded += OnLoaded;
        Closed += OnClosed;
        KeyDown += (_, _) => Close();
        MouseDown += (_, _) => Close();
        MouseMove += OnMouseMove;

        _mouseInitTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _mouseInitTimer.Tick += (_, _) =>
        {
            _mouseInitTimer.Stop();
            _initialPosition = GetMousePosition();
            _initializedMouse = true;
        };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _mouseInitTimer.Start();
        try
        {
            await _player.RunAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_initializedMouse)
        {
            return;
        }

        var current = GetMousePosition();
        var dx = Math.Abs(current.X - _initialPosition.X);
        var dy = Math.Abs(current.Y - _initialPosition.Y);
        if (dx > 12 || dy > 12)
        {
            Close();
        }
    }

    private Point GetMousePosition()
    {
        var position = Mouse.GetPosition(this);
        return position;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _cts.Cancel();
        _player.Dispose();
    }
}
