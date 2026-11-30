# Modwright MC

## Bring your Minecraft server pack. Bring your friends.

Modwright MC makes hosting a Minecraft Java server on Windows simple. Choose a server folder, adjust the settings that matter, and let the app handle Java, setup, and server controls. Check your connection info, press **Start**, and get your group playing.

![Modwright MC setup and quick settings](setup.png)

![Modwright MC server controls and connection info](server-controls.png)

## What it does

- Prepares an empty folder with Mojang's latest official vanilla server.
- Uses an existing top-level server.jar, or exactly one minecraft_server*.jar in the selected folder.
- Adds a portable Eclipse Temurin Java runtime when a compatible Java version is unavailable.
- Lets you adjust server name, game mode, difficulty, max players, view distance, simulation distance, PvP, whitelist, and RAM.
- Shows and copies your local LAN connection address.
- Provides Start and graceful Stop controls, live server output, and server command input.
- Can request administrator permission to add a private/domain Windows Firewall rule for TCP port 25565.

### Server pack compatibility

For an existing pack, select the folder containing a supported standalone server JAR. This version does not import ZIP files or run mod-loader pack launch scripts, so it is not compatible with every Forge, Fabric, or other server pack yet. If the selected folder has no supported JAR, the app prepares a vanilla server there.

For friends joining from outside your local network, router port forwarding may also be required. Modwright MC does not change router settings. It supports Minecraft Java Edition servers.

## Download and run

Download ModwrightMC.exe from the [Releases](https://github.com/Sherrifpowpow/modwright-mc-server/releases) page and open it on Windows. Choose a server folder, accept the Minecraft EULA in the app, then press **Setup and Start**.

## Build from source

The source is C# for Windows Forms and requires the Windows .NET Framework C# compiler. The repository includes Program.cs.

## Third-party services

- Server files are downloaded from Mojang's official version manifest.
- Portable Java runtimes are downloaded from the Eclipse Adoptium API.

Modwright MC is an independent community utility and is not affiliated with or endorsed by Mojang or Microsoft.
