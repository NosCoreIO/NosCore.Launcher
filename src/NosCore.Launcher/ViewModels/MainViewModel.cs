using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NosCore.Launcher.Models;
using NosCore.Launcher.Services;

namespace NosCore.Launcher.ViewModels;

public sealed record LinkItem(string Label, string Url, bool IsFirst);

public sealed record NewsItem(string Headline, string Url)
{
    public bool HasUrl => !string.IsNullOrWhiteSpace(Url);
}

public sealed record AdItem(string Name, string ImageUrl, string Url, string Description);

public sealed record Credentials(string Username, string Password, string? Mfa, bool Remember);

public sealed partial class MainViewModel : ObservableObject
{
    private readonly UserSettingsService _settingsService;
    private readonly LauncherConfigService _configService;
    private readonly DispatcherTimer _adTimer;

    private LauncherConfig _config = new();
    private string? _pendingPassword;
    private string? _pendingMfa;

    /// <summary>Set by the view to show the login dialog for a server. A null result means cancelled.</summary>
    public Func<string, Credentials?>? RequestCredentials { get; set; }

    /// <summary>Set by the view to show the settings dialog. False means cancelled.</summary>
    public Func<UserSettings, bool>? RequestSettings { get; set; }

    public MainViewModel(UserSettingsService settingsService, LauncherConfigService configService)
    {
        _settingsService = settingsService;
        _configService = configService;
        Settings = settingsService.Load();
        _username = Settings.LastUsername;

        _adTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
        _adTimer.Tick += (_, _) => NextAd();
    }

    public UserSettings Settings { get; }

    public ObservableCollection<LinkItem> Links { get; } = new();

    public ObservableCollection<NewsItem> News { get; } = new();

    public ObservableCollection<AdItem> Ads { get; } = new();

    [ObservableProperty]
    private string _title = "NosCore";

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string? _backgroundUrl;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccountLabel))]
    private string _username;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccountLabel))]
    [NotifyPropertyChangedFor(nameof(AccountAction))]
    private bool _isSignedIn;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand), nameof(AccountCommand), nameof(EditSettingsCommand))]
    private bool _isBusy;

    /// <summary>False while the server is unknown, so nothing signs in to the wrong one.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand), nameof(AccountCommand))]
    private bool _isServerKnown;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private AdItem? _currentAd;

    public string AccountLabel => IsSignedIn ? Username : "Sign in";

    public string AccountAction => IsSignedIn ? "Sign out" : "Sign in";

    private string Server => _config.Auth.BaseAddress;

    public async Task LoadServerAsync(CancellationToken ct)
    {
        IsServerKnown = false;
        IsSignedIn = false;
        _pendingPassword = null;
        _pendingMfa = null;
        _adTimer.Stop();
        Links.Clear();
        News.Clear();
        Ads.Clear();

        var result = await _configService.LoadAsync(Settings.ConfigUrl, ct);
        _config = result.Config;

        Title = _config.Title;
        Description = _config.Description;
        // Every URL below comes from a file we do not control. Image.Source will
        // resolve a file: or UNC source, which on a remote share means an
        // outbound SMB handshake carrying the current user's credentials, so
        // anything that is not http(s) is dropped rather than rendered.
        BackgroundUrl = UrlPolicy.Sanitise(_config.BackgroundUrl);

        foreach (var (label, url) in _config.Links.Where(l => UrlPolicy.IsWebUrl(l.Value)))
        {
            Links.Add(new LinkItem(label, url, IsFirst: Links.Count == 0));
        }

        foreach (var (headline, url) in _config.News)
        {
            // A headline with no usable link still belongs on the panel, as text.
            News.Add(new NewsItem(headline, UrlPolicy.IsWebUrl(url) ? url : string.Empty));
        }

        foreach (var (name, ad) in _config.Ads.Where(a => UrlPolicy.IsWebUrl(a.Value.Img)))
        {
            Ads.Add(new AdItem(name, ad.Img, UrlPolicy.IsWebUrl(ad.Url) ? ad.Url : string.Empty, ad.Description));
        }
        CurrentAd = Ads.FirstOrDefault();
        if (Ads.Count > 1)
        {
            _adTimer.Start();
        }

        Status = result.Source switch
        {
            ConfigSource.Remote => string.Empty,
            ConfigSource.Cache => "Offline — showing the last server info we saw.",
            // Not an error: no config URL is the local-development case, and the
            // built-in defaults already point at a NosCore on 127.0.0.1.
            _ when string.IsNullOrWhiteSpace(Settings.ConfigUrl) =>
                $"Local defaults — signing in against {_config.Auth.BaseAddress}. "
                + "Set a launcher config URL in settings for server branding and news.",
            _ => $"Could not load the launcher config: {result.Error}",
        };

        // A remembered account is shown as signed in, but the credential is only
        // spent when Play is pressed: an auth code is short-lived, so fetching
        // one at startup would usually mean fetching it twice.
        if (Settings.RememberMe
            && !string.IsNullOrWhiteSpace(Settings.LastUsername)
            && CredentialStore.Load(Server, Settings.LastUsername) is not null)
        {
            IsSignedIn = true;
        }
        IsServerKnown = result.Source is not ConfigSource.Default || string.IsNullOrWhiteSpace(Settings.ConfigUrl);
    }

    private void NextAd()
    {
        if (Ads.Count == 0)
        {
            return;
        }
        var index = CurrentAd is null ? -1 : Ads.IndexOf(CurrentAd);
        CurrentAd = Ads[(index + 1) % Ads.Count];
    }

    [RelayCommand]
    private void SelectAd(AdItem? ad)
    {
        if (ad is null)
        {
            return;
        }
        CurrentAd = ad;
        // Restart the dwell so a deliberate pick is not yanked away immediately.
        _adTimer.Stop();
        if (Ads.Count > 1)
        {
            _adTimer.Start();
        }
    }

    [RelayCommand]
    private void OpenUrl(string? url)
    {
        // UseShellExecute hands the string to whichever protocol handler is
        // registered for its scheme, and the string came out of the hosted
        // config. Only a browsable http(s) URL gets that far.
        if (!UrlPolicy.TryParse(url, out var target))
        {
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(target!.ToString()) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Status = $"Could not open {target}: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private void Account()
    {
        if (IsSignedIn)
        {
            var cleared = CredentialStore.Delete(Server, Username);
            _pendingPassword = null;
            _pendingMfa = null;
            IsSignedIn = false;
            Status = cleared
                ? "Signed out."
                : "Signed out, but the saved password could not be removed from Credential Manager.";
            return;
        }
        SignIn();
    }

    [RelayCommand(CanExecute = nameof(CanEditSettings))]
    private async Task EditSettingsAsync()
    {
        if (RequestSettings?.Invoke(Settings) is not true)
        {
            return;
        }
        if (!TrySaveSettings())
        {
            return;
        }

        IsBusy = true;
        try
        {
            await LoadServerAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private async Task PlayAsync()
    {
        IsBusy = true;
        try
        {
            var needsMfa = Settings.UsesMfa && _pendingMfa is null;
            if ((!IsSignedIn || needsMfa) && !SignIn())
            {
                return;
            }

            var password = _pendingPassword ?? CredentialStore.Load(Server, Username);
            if (string.IsNullOrEmpty(password))
            {
                Status = "The saved password is gone — sign in again.";
                IsSignedIn = false;
                return;
            }

            var launcher = new GameLauncher(message => Status = message);
            // Dropped before it is sent: the code is single-use even when the launch fails afterwards.
            var mfa = _pendingMfa;
            _pendingMfa = null;
            await launcher.LaunchAsync(_config, Settings, Username, password, mfa, CancellationToken.None);
            TrySaveSettings();
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanPlay() => !IsBusy && IsServerKnown;

    private bool CanEditSettings() => !IsBusy;

    private bool TrySaveSettings()
    {
        try
        {
            _settingsService.Save(Settings);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"The settings could not be saved: {ex.Message}";
            return false;
        }
    }

    private bool SignIn()
    {
        if (RequestCredentials?.Invoke(Server) is not { } credentials)
        {
            return false;
        }

        Username = credentials.Username;
        Settings.LastUsername = credentials.Username;
        Settings.RememberMe = credentials.Remember;
        Settings.UsesMfa = credentials.Mfa is not null;
        _pendingPassword = credentials.Password;
        _pendingMfa = credentials.Mfa;
        IsSignedIn = true;
        Status = string.Empty;

        if (TrySaveSettings() && !TryRemember(credentials))
        {
            Status = credentials.Remember
                ? "Signed in, but the password could not be saved to Credential Manager."
                : "Signed in, but an earlier saved password could not be removed from Credential Manager.";
        }
        return true;
    }

    private bool TryRemember(Credentials credentials)
    {
        if (!credentials.Remember)
        {
            return CredentialStore.Delete(Server, credentials.Username);
        }

        try
        {
            CredentialStore.Save(Server, credentials.Username, credentials.Password);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
