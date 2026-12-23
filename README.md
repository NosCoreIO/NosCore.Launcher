<p align="center">
  <img width="200" alt="NosCore" src="https://raw.githubusercontent.com/NosCoreIO/NosCore.Packets/master/icon.png"/>
</p>

<h1 align="center">NosCore.Launcher</h1>

<p align="center">
  <a href="https://github.com/NosCoreIO/NosCore.Launcher/actions/workflows/dotnet.yml"><img alt="Build" src="https://github.com/NosCoreIO/NosCore.Launcher/actions/workflows/dotnet.yml/badge.svg?branch=master"/></a>
  <a href="https://discord.gg/Eu3ETSw"><img alt="Discord" src="https://img.shields.io/badge/Discord-join-5865F2?style=flat-square&logo=discord&logoColor=white"/></a>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-blue?style=flat-square"/></a>
</p>

Launcher for [NosCore](https://github.com/NosCoreIO/NosCore) servers: it signs in, prepares a copy of your NosTale
client and starts the game. A WPF app for Windows, not released yet.

## What Play does

1. **Signs in** to the server's web API and gets a short-lived login code.
2. **Prepares the client.** Copies your `NostaleClientX.exe` under another name, with the server's address and the
   wrapper import changed. The original is never modified, and another file already
   using that name is kept as `.bak`.
3. **Writes `noscore_gf.dll`** next to it, which stands in for the Gameforge wrapper.
4. **Starts the game** with the login code in its environment.

The first three come from [NosCore.ClientTools](https://github.com/NosCoreIO/NosCore.DeveloperTools). No Gameforge
launcher is needed.

## Requirements

- Windows
- A NosCore server with its web API running
- Your own `NostaleClientX.exe`; no game file is shipped here

## Settings

The client's path, the name of the copy, the region, the locale and the configuration address are kept in
`%LocalAppData%\NosCore.Launcher\settings.json`. A remembered password goes to the Windows Credential Manager, under
`NosCore.Launcher:<server>:<username>`, and is only used for that server. An account with an MFA code is asked for a new
one at every launch.

## launcher.json

A server describes itself in a JSON file it hosts; put its address in the settings. Without one the launcher signs in to
a NosCore on this computer. The last file read is kept, so the launcher still opens when the host is down.

```json
{
  "Title": "NosCore",
  "Description": "A NosTale server running on NosCore.",
  "LoginServerIp": "127.0.0.1",
  "BackgroundUrl": "",
  "Auth": { "Url": "http://127.0.0.1", "Port": 8080 },
  "Links": { "Website": "https://github.com/NosCoreIO/NosCore", "Discord": "" },
  "News": { "Server is up": "https://example.invalid/news/1" },
  "Ads": {
    "Launch week": { "Img": "https://example.invalid/ad.png", "Url": "", "Description": "" }
  }
}
```

`Links` and `News` go from a label to an address; news without an address is shown as text. `Ads` turn every 7 seconds.
Only `http` and `https` addresses are used. `LoginServerIp` is written into the client, whose login port does not change.
On a public server, serve both this file and `Auth` over `https` with a trusted certificate: passwords go to `Auth`, and
this file says where that is. The sign-in window shows the address. When the file cannot be read and was never read
before, Play stays disabled.

## Building

Requires the .NET 11 SDK.

```bash
dotnet build
```

A single self-contained `.exe`:

```bash
dotnet publish src/NosCore.Launcher -c Release -o ./publish
```

## Contributing

Questions, ideas and pull requests are welcome; most of the discussion happens on [Discord](https://discord.gg/Eu3ETSw).
It targets Windows only. Any editor that handles .NET 11 works.
In Visual Studio, [Roslynator](https://github.com/dotnet/roslynator) and
[ReSharper](https://www.jetbrains.com/resharper/) help keep to the code style.

## Supporting NosCore

NosCore is a spare-time open source project. Sponsoring buys time spent on the emulator and the packages around it,
and gives the **Supporter** role on Discord.

<p>
  <a href="https://github.com/sponsors/0Lucifer0"><img alt="Sponsor on GitHub" src="https://img.shields.io/badge/GitHub-sponsor-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white"/></a>
  <a href="https://ko-fi.com/A3562BQV"><img alt="Support on Ko-fi" src="https://img.shields.io/badge/Ko--fi-support-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white"/></a>
  <a href="https://www.patreon.com/bePatron?u=6503887"><img alt="Become a patron" src="https://img.shields.io/badge/Patreon-become_a_patron-F96854?style=for-the-badge&logo=patreon&logoColor=white"/></a>
</p>

Thanks to [Navicat](https://www.navicat.com) for supporting the project.

<a href="https://www.navicat.com"><img height="60" alt="Navicat" src="https://user-images.githubusercontent.com/35202750/207230064-dcf23adc-9e96-4481-9a53-cd212f5bd60e.png"/></a>

## Legal

NosCore is an independent, unofficial project for educational use. It is not affiliated with, authorized, maintained,
sponsored or endorsed by Gameforge or any of its affiliates; NosTale is a trademark of Gameforge. Using it may be
against the terms of service of NosTale servers.

Released under the [MIT License](LICENSE).
