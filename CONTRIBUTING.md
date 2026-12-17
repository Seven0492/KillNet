# Contributing to KillNet

Thanks for helping improve KillNet. Before writing code, check the [architecture reference](docs/architecture.md) and [settings reference](docs/settings.md).

## Building from Source

KillNet targets `netstandard2.1` and references ULTRAKILL's managed assemblies plus BepInEx 5 (`BepInEx.dll`, `0Harmony.dll`).

### Prerequisites

- .NET SDK 6.0 or newer
- An installed copy of ULTRAKILL with **BepInEx 5** unpacked (so `BepInEx/core/` and `ULTRAKILL_Data/Managed/` exist)

### Build Variants

`Killcraft.csproj` supports two configurations:

1. **Steam-only KillNet build (`KILLNET_ONLY`)** — what KillNet releases ship (no Minecraft IPC, local TCP listener, Discord RPC, or `LocalLink`):
   ```bash
   dotnet build -c Release -p:KillNetOnly=true -p:GameDir="/path/to/ULTRAKILL"
   ```
   Outputs `bin/Release/killnet/KillNet.dll` and deploys to `$(PluginDir)` (override `-p:PluginDir="/tmp/out"` if you do not want builds touching your live game folder).

2. **Full Killcraft build** — includes all Killcraft/Minecraft integration files and `second-player.bat`:
   ```bash
   dotnet build -c Release -p:GameDir="/path/to/ULTRAKILL"
   ```
   Outputs `bin/Release/netstandard2.1/Killcraft.dll`.

**Verify both targets compile before opening a PR.** Adding or changing a shared symbol without updating `src/KillNetOnly.cs` (or gating Minecraft-only references behind `#if !KILLNET_ONLY`) can leave one of the two builds broken.

### `killcraft-shaders.bundle`

`ShaderPack.cs` loads optional post-processing shaders (`Hidden/Killcraft/Post`, `SunDepth`, `SunColor`, `Water`) from `killcraft-shaders.bundle` next to the plugin DLL. That asset bundle is built with Unity 2022.3.29f1 from the upstream Killcraft shader project; when testing source builds of KillNet, copy `killcraft-shaders.bundle` from a KillNet release zip if you want post-processing shaders active (the mod still runs normally without it).

## Testing Changes

Run the headless regression checks with the .NET 10 SDK from the repository root. These compile the microphone, revive and replay transfer logic directly. No game files or Steam account are required.

```sh
dotnet run --project tests
```

To also verify the BepInEx incompatibility declarations in both Release builds, pass their paths after `--`.

```sh
dotnet run --project tests -- bin/Release/killnet/netstandard2.1/KillNet.dll bin/Release/netstandard2.1/Killcraft.dll
```

For an in-game compatibility check, use separate test profiles. KillNet should load by itself. With Polarite or Testrite enabled alongside it, BepInEx should log the incompatibility and skip KillNet before it registers any hooks. Disable the other multiplayer mod and restart to restore KillNet.

For a lobby switch, join another party during an open vote. Check that the old peers, rules and level picks disappear immediately. A host handoff within the same party should preserve the rules.

- **Two-Steam-account testing (recommended for Steam SDR & lobbies):** Test `KillNetOnly=true` builds with two separate Steam clients/accounts because `SteamNetworkingSockets` SDR relays, Steam lobbies, and Rich Presence require live Steam sessions.
- **Single-PC local testing (`LocalLink` / `second-player.bat`, full build only):**
  - `second-player.bat` launches a second ULTRAKILL instance with `-killcraftPlayer 2` (using separate config `dev.killcraft.p2.cfg` and `OwnFolders` save/prefs isolation) and routes packets over localhost via `src/Net/LocalLink.cs`.
  - `LocalLink` and `OwnFolders` are excluded from `KillNetOnly=true` builds (stubbed out in `src/KillNetOnly.cs`), so single-PC two-window testing requires the full build (`Killcraft.dll`).
- **Network & visual diagnostics:**
  - Enable `Debug.Diagnostics = true` in `dev.killcraft.cfg` to press `F8` inside a level and visualize remote players' raw network position (red) vs interpolated render position (green), plus extra collision/timing logs.
  - Set `Debug.SimLatencyMs` and `Debug.SimLossPercent` to test interpolation and packet loss handling locally.

## Code & PR Conventions

- **Namespace & structure:** Keep code in `namespace Killcraft`. Multiplayer systems live under `src/Net/`, UI/menus under `src/`, and `KILLNET_ONLY` no-op stubs in `src/KillNetOnly.cs`.
- **Keep versions synced:** The `[BepInPlugin("dev.killcraft", "Killcraft", "<version>")]` attribute in `src/Plugin.cs` and `<Version>` in `Killcraft.csproj` must match (the Windows launcher reads the assembly version).
- **Backward-compatible wire format:** When extending existing packets (for example `Profiles.ProfileMessage` or `Room` packets), append new fields at the end and guard reads on `r.BaseStream.Length - r.BaseStream.Position >= N` so peers on slightly older compatible builds do not fail to parse.
- **Checkpoints & cloned rooms:** Never assume scene object `GetInstanceID()` matches across clients, and be careful when caching components inside rooms that `CheckPoint` can destroy/re-clone. Use `EnemySync.PathId(transform)` (which strips `(Clone)` and tags `CheckPoint.defaultRooms` templates) and reset or refresh caches when levels or checkpoints reset.
- **Keep docs updated:** If you add a packet ID, `WorldSync` sub-kind, config entry, or chat command, update [docs/architecture.md](docs/architecture.md) and [docs/settings.md](docs/settings.md) in the same PR.
