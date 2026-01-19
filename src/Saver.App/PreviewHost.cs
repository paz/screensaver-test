using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Saver.Core;
using Saver.Hosts;

namespace Saver.App;

public sealed class PreviewHost : IDisposable
{
    private readonly IntPtr _parentHandle;
    private readonly HwndSource _source;
    private readonly AssetPlayer _player;
    private readonly CancellationTokenSource _cts = new();

    public PreviewHost(IntPtr parentHandle, AppSettings settings, WebViewEnvironmentProvider environmentProvider)
    {
        _parentHandle = parentHandle;
        var clientRect = GetClientRect(parentHandle);

        var parameters = new HwndSourceParameters("PreviewHost")
        {
            ParentWindow = parentHandle,
            WindowStyle = NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE,
            Width = clientRect.Width,
            Height = clientRect.Height
        };

        _source = new HwndSource(parameters);
        var root = new Grid();
        _source.RootVisual = root;

        var previewSettings = settings with
        {
            Playback = settings.Playback with { MuteInPreview = true, Randomize = false },
            Assets = settings.Assets.Length > 0 ? new[] { settings.Assets[0] } : Array.Empty<Asset>()
        };

        _player = new AssetPlayer(root, previewSettings, environmentProvider);
        _player.Initialize(AssetPlaybackMode.Preview);

        _source.Disposed += (_, _) => Shutdown();
    }

    public void Show()
    {
        _ = RunAsync();
    }

    private async Task RunAsync()
    {
        try
        {
            await _player.RunAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _player.Dispose();
        _source.Dispose();
    }

    private void Shutdown()
    {
        Dispose();
        Application.Current.Dispatcher.Invoke(() => Application.Current.Shutdown());
    }

    private static Rect GetClientRect(IntPtr hwnd)
    {
        if (!NativeMethods.GetClientRect(hwnd, out var rect))
        {
            return Rect.Empty;
        }

        return new Rect(0, 0, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    private static class NativeMethods
    {
        public const int WS_CHILD = 0x40000000;
        public const int WS_VISIBLE = 0x10000000;

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hwnd, out RECT rect);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
