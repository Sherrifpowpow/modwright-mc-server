# Modwright MC

A small Windows app for setting up and managing a vanilla Minecraft Java Edition server. Choose a folder, set a few options, and let Modwright MC prepare and start the server.

## Features

- Downloads Mojang's latest official vanilla server when there is no server JAR in the selected folder.
- Adds a portable Eclipse Temurin Java runtime when a compatible Java version is unavailable.
- Configures server name, game mode, difficulty, max players, view distance, simulation distance, PvP, whitelist, and RAM.
- Shows and copies the local LAN connection address.
- Includes Start and graceful Stop controls, live server output, and server command input.
- Optionally requests administrator permission to add a private/domain Windows Firewall rule for TCP port 25565.

For players joining from outside the local network, router port forwarding may also be required. Modwright MC does not change router settings. It supports Minecraft Java Edition servers.

## Download and run

Download `ModwrightMC.exe` from the [Releases](https://github.com/Sherrifpowpow/modwright-mc-server/releases) page and open it on Windows. Choose a server folder and accept the Minecraft EULA in the app before pressing **Setup and Start**.

## Build from source

Requires the Windows .NET Framework C# compiler. In PowerShell, from this repository folder:

```powershell
$cscPath = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) { $cscPath = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
& $cscPath /nologo /target:winexe /out:ModwrightMC.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll Program.cs
```

## Third-party services

- Server files are downloaded from Mojang's official version manifest.
- Portable Java runtimes are downloaded from the Eclipse Adoptium API.

Modwright MC is an independent community utility and is not affiliated with or endorsed by Mojang or Microsoft.
