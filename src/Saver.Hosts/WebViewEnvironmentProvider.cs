using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Saver.Core;

namespace Saver.Hosts;

public sealed class WebViewEnvironmentProvider
{
    private readonly object _lock = new();
    private Task<CoreWebView2Environment>? _environmentTask;

    public Task<CoreWebView2Environment> GetAsync(Dispatcher dispatcher)
    {
        lock (_lock)
        {
            _environmentTask ??= CreateAsync(dispatcher);
            return _environmentTask;
        }
    }

    private static Task<CoreWebView2Environment> CreateAsync(Dispatcher dispatcher)
    {
        if (dispatcher.CheckAccess())
        {
            return CoreWebView2Environment.CreateAsync(null, SettingsPaths.WebView2UserDataFolder);
        }

        var tcs = new TaskCompletionSource<CoreWebView2Environment>();
        dispatcher.InvokeAsync(async () =>
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, SettingsPaths.WebView2UserDataFolder);
                tcs.TrySetResult(env);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }
}
