namespace NosCore.Launcher.Models;

/// <summary>Machine-local choices. Credentials live in Windows Credential Manager, not here.</summary>
public sealed class UserSettings
{
    /// <summary>Pristine <c>NostaleClientX.exe</c> the launcher patches from.</summary>
    public string ClientExePath { get; set; } = string.Empty;

    /// <summary>Filename written next to the source client. Patched afresh on every launch.</summary>
    public string PatchedExeName { get; set; } = "NosCore.exe";

    /// <summary>The patched client this launcher last wrote, so any other file of that name is backed up first.</summary>
    public string PatchedExePath { get; set; } = string.Empty;

    public string Region { get; set; } = "EN";

    public string Locale { get; set; } = "en_US";

    public string LastUsername { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;

    /// <summary>The account signs in with an MFA code, which is single-use, so every launch asks for a new one.</summary>
    public bool UsesMfa { get; set; }

    /// <summary>Overrides the hosted config URL. Empty means use the built-in default.</summary>
    public string ConfigUrl { get; set; } = string.Empty;
}
