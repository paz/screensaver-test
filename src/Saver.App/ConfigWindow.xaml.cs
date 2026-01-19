using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using Saver.Core;

namespace Saver.App;

public partial class ConfigWindow
{
    private readonly SettingsService _settingsService;
    private readonly ConfigViewModel _viewModel;

    public ConfigWindow(AppSettings settings, SettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _viewModel = new ConfigViewModel(settings);
        DataContext = _viewModel;
    }

    public AssetType[] AssetTypes => Enum.GetValues<AssetType>();

    private void OnAddAsset(object sender, RoutedEventArgs e)
    {
        var asset = new AssetItem
        {
            Type = AssetType.Video,
            Source = string.Empty,
            DurationSeconds = _viewModel.DefaultDurationSeconds,
            Fit = "Contain"
        };
        _viewModel.Assets.Add(asset);
        _viewModel.SelectedAsset = asset;
    }

    private void OnRemoveAsset(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedAsset is null)
        {
            return;
        }

        _viewModel.Assets.Remove(_viewModel.SelectedAsset);
        _viewModel.SelectedAsset = _viewModel.Assets.FirstOrDefault();
    }

    private void OnMoveUp(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedAsset is null)
        {
            return;
        }

        var index = _viewModel.Assets.IndexOf(_viewModel.SelectedAsset);
        if (index <= 0)
        {
            return;
        }

        _viewModel.Assets.Move(index, index - 1);
    }

    private void OnMoveDown(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedAsset is null)
        {
            return;
        }

        var index = _viewModel.Assets.IndexOf(_viewModel.SelectedAsset);
        if (index < 0 || index >= _viewModel.Assets.Count - 1)
        {
            return;
        }

        _viewModel.Assets.Move(index, index + 1);
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var settings = _viewModel.ToSettings();
        var validation = SettingsValidation.Validate(settings);
        if (!validation.IsValid)
        {
            MessageBox.Show(
                "Settings validation failed:\n" + string.Join("\n", validation.Errors),
                "YourSaver",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _settingsService.Save(settings);
        MessageBox.Show("Settings saved.", "YourSaver", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

public sealed class ConfigViewModel : INotifyPropertyChanged
{
    public ObservableCollection<AssetItem> Assets { get; }
    private AssetItem? _selectedAsset;

    public AssetItem? SelectedAsset
    {
        get => _selectedAsset;
        set => SetField(ref _selectedAsset, value);
    }

    public bool Randomize { get; set; }
    public int DefaultDurationSeconds { get; set; }
    public bool MuteInSaver { get; set; }
    public bool MuteInPreview { get; set; }
    public bool LoopVideos { get; set; }
    public bool LocalOnlyHtml { get; set; }
    public string AllowedDomainsText { get; set; } = string.Empty;

    public ConfigViewModel(AppSettings settings)
    {
        Assets = new ObservableCollection<AssetItem>(
            settings.Assets.Select(asset => new AssetItem(asset)));
        SelectedAsset = Assets.FirstOrDefault();

        Randomize = settings.Playback.Randomize;
        DefaultDurationSeconds = settings.Playback.DefaultDurationSeconds;
        MuteInSaver = settings.Playback.MuteInSaver;
        MuteInPreview = settings.Playback.MuteInPreview;
        LoopVideos = settings.Playback.LoopVideos;

        LocalOnlyHtml = settings.Security.LocalOnlyHtml;
        AllowedDomainsText = string.Join(",", settings.Security.AllowedDomains);
    }

    public AppSettings ToSettings()
    {
        return new AppSettings(
            new PlaybackSettings(
                Randomize,
                DefaultDurationSeconds,
                MuteInSaver,
                MuteInPreview,
                LoopVideos),
            new SecuritySettings(
                LocalOnlyHtml,
                AllowedDomainsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)),
            Assets.Select(asset => asset.ToAsset()).ToArray());
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed class AssetItem : INotifyPropertyChanged
{
    private AssetType _type;
    private string _source = string.Empty;
    private int _durationSeconds;
    private string _fit = "Contain";

    public AssetItem()
    {
    }

    public AssetItem(Asset asset)
    {
        _type = asset.Type;
        _source = asset.Source;
        _durationSeconds = asset.DurationSeconds;
        _fit = asset.Fit;
    }

    public AssetType Type
    {
        get => _type;
        set => SetField(ref _type, value);
    }

    public string Source
    {
        get => _source;
        set => SetField(ref _source, value);
    }

    public int DurationSeconds
    {
        get => _durationSeconds;
        set => SetField(ref _durationSeconds, value);
    }

    public string Fit
    {
        get => _fit;
        set => SetField(ref _fit, value);
    }

    public string Display => $"{Type}: {Source}";

    public Asset ToAsset() => new(Type, Source, DurationSeconds, Fit);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Display)));
    }
}
