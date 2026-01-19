using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Saver.Core;

namespace Saver.Hosts;

public sealed class MpvAssetHost : HwndHost, IAssetHost
{
    private readonly MpvController _controller = new();
    private IntPtr _hwnd;
    private AssetPlaybackMode _mode;
    private PlaybackSettings? _playbackSettings;

    public UIElement View => this;

    public void Initialize(AssetPlaybackMode mode, PlaybackSettings playbackSettings, SecuritySettings securitySettings)
    {
        _mode = mode;
        _playbackSettings = playbackSettings;
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        _hwnd = NativeMethods.CreateWindowEx(
            0,
            "static",
            "",
            NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE,
            0,
            0,
            (int)Math.Max(ActualWidth, 1),
            (int)Math.Max(ActualHeight, 1),
            hwndParent.Handle,
            IntPtr.Zero,
            IntPtr.Zero,
            IntPtr.Zero);

        _controller.Initialize(_hwnd, _playbackSettings, _mode);
        return new HandleRef(this, _hwnd);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        _controller.Dispose();
        NativeMethods.DestroyWindow(hwnd.Handle);
    }

    protected override void OnWindowPositionChanged(Rect rcBoundingBox)
    {
        base.OnWindowPositionChanged(rcBoundingBox);
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.SetWindowPos(
                _hwnd,
                IntPtr.Zero,
                0,
                0,
                (int)rcBoundingBox.Width,
                (int)rcBoundingBox.Height,
                NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        }
    }

    public async Task ShowAsync(Asset asset, CancellationToken cancellationToken)
    {
        if (asset.Type == AssetType.Video)
        {
            _controller.PlayVideo(asset.Source);
        }
        else
        {
            _controller.ShowImage(asset.Source);
        }

        if (asset.DurationSeconds > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(asset.DurationSeconds), cancellationToken);
        }
        else if (_playbackSettings is not null && asset.Type != AssetType.Video)
        {
            await Task.Delay(TimeSpan.FromSeconds(_playbackSettings.DefaultDurationSeconds), cancellationToken);
        }
    }

    public void Stop() => _controller.Stop();
}

internal sealed class MpvController : IDisposable
{
    private IntPtr _mpvHandle;
    private bool _initialized;

    public void Initialize(IntPtr hwnd, PlaybackSettings? playbackSettings, AssetPlaybackMode mode)
    {
        if (_initialized)
        {
            return;
        }

        _mpvHandle = NativeMethods.mpv_create();
        if (_mpvHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("mpv_create failed.");
        }

        NativeMethods.mpv_set_option_string(_mpvHandle, "hwdec", "auto-safe");
        NativeMethods.mpv_set_option_string(_mpvHandle, "vo", "gpu-next");
        NativeMethods.mpv_set_option_string(_mpvHandle, "ytdl", "no");
        NativeMethods.mpv_set_option_string(_mpvHandle, "scripts", "no");

        var mute = mode == AssetPlaybackMode.Preview ? playbackSettings?.MuteInPreview == true : playbackSettings?.MuteInSaver == true;
        NativeMethods.mpv_set_option_string(_mpvHandle, "mute", mute ? "yes" : "no");
        NativeMethods.mpv_set_option_string(_mpvHandle, "loop-file", playbackSettings?.LoopVideos == true ? "inf" : "no");
        NativeMethods.mpv_set_option_string(_mpvHandle, "wid", hwnd.ToInt64().ToString());

        var result = NativeMethods.mpv_initialize(_mpvHandle);
        if (result < 0)
        {
            throw new InvalidOperationException("mpv_initialize failed.");
        }

        _initialized = true;
    }

    public void PlayVideo(string path) => LoadFile(path);

    public void ShowImage(string path) => LoadFile(path);

    public void Stop()
    {
        if (_mpvHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.mpv_command(_mpvHandle, new[] { "stop", null });
    }

    private void LoadFile(string path)
    {
        if (_mpvHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.mpv_command(_mpvHandle, new[] { "loadfile", path, "replace", null });
    }

    public void Dispose()
    {
        if (_mpvHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.mpv_terminate_destroy(_mpvHandle);
        _mpvHandle = IntPtr.Zero;
    }
}

internal static class NativeMethods
{
    public const int WS_CHILD = 0x40000000;
    public const int WS_VISIBLE = 0x10000000;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateWindowEx(
        int exStyle,
        string className,
        string windowName,
        int style,
        int x,
        int y,
        int width,
        int height,
        IntPtr hwndParent,
        IntPtr hMenu,
        IntPtr hInstance,
        IntPtr lpParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool DestroyWindow(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(
        IntPtr hwnd,
        IntPtr hwndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint flags);

    [DllImport("mpv-1.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr mpv_create();

    [DllImport("mpv-1.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern int mpv_initialize(IntPtr mpvHandle);

    [DllImport("mpv-1.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern void mpv_terminate_destroy(IntPtr mpvHandle);

    [DllImport("mpv-1.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern int mpv_set_option_string(IntPtr mpvHandle, string name, string value);

    [DllImport("mpv-1.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern int mpv_command(IntPtr mpvHandle, string[] args);
}
