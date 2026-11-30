# Modwright MC

Tiny Windows Forms helper for setting up and starting a vanilla Minecraft Java Edition server.

## Run

Open `outputs/ModwrightMC.exe` on Windows. Choose a server folder, adjust the quick settings, and accept the Minecraft EULA before pressing **Setup and Start**.

The app uses `server.jar` or a single `minecraft_server*.jar` already in the folder. If neither is present, it downloads the latest official vanilla server jar from Mojang's version manifest and checks the Java version required by that release. If a compatible Java runtime is missing, it downloads a portable Eclipse Temurin JRE into the server folder, so it does not need to install Java system-wide.

Quick settings write the server name/MOTD, game mode, difficulty, player cap, view distance, simulation distance, PvP, and whitelist values into `server.properties`. The RAM setting controls the Java heap size. On the **Server** tab, use Start and Stop to manage the server, view its log, and send commands such as `whitelist add PlayerName`. Stop uses Minecraft's normal save-and-shutdown command. Connection info shows the local LAN address and can copy it to the clipboard.

The optional firewall checkbox asks Windows for administrator permission, then adds an inbound TCP 25565 rule for Domain and Private network profiles. Declining the Windows prompt does not stop server setup. Router port forwarding is not changed. This is for Java Edition servers.

## Build

The checked-in C# source targets the Windows .NET Framework and uses only framework assemblies. From a Windows PowerShell prompt with the .NET Framework compiler installed:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:outputs\ModwrightMC.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll work\BlockStart\Program.cs
```
