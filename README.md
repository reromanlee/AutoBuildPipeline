### About AutoBuildPipeline

One-click release and preview build pipeline for Unity across Android, WebGL, Windows, macOS, and Linux with automatic semantic versioning, vault keystore signing, and crash-safe recovery.

Choose `Build > Patch Release` to increment the semantic version and build number, sign Android builds from the OS credential vault, apply WebGL Brotli and IL2CPP size optimizations, strip `*_DoNotShip` folders, and write `build-info.json` and `build-size-report.json` next to the output. `Build > Preview and Run` builds an identifiable preview such as `1.6.4-dev+261101.1432.3f2a9c1` without mutating project settings.

Versions, output paths, byte budgets, and credentials are validated before any project setting changes. Temporary Player Settings revert automatically after every build or interrupted editor session, and failed builds restore the previous output folder. One batchmode entry point (`CommandLineBuild.Run`) drives local scripts, GitHub Actions, and GameCI identically.

### Features

1. One-click `Build` menu and platform switcher across Android, WebGL, Windows, macOS, and Linux.
2. Patch, minor, major, and exact releases plus identifiable timestamped previews.
3. Automatic Android version codes, macOS build numbers, and token-based folder/file patterns.
4. WebGL Brotli release optimization, `*_DoNotShip` cleanup, and on-disk byte-budget auditing.
5. Android signing with credentials stored in the OS vault and release native debug symbols.
6. Crash-safe `PlayerSettings` restore point and automatic rollback of failed build folders.
7. `build-info.json` and `build-size-report.json` reports next to build outputs.
8. `AutoBuilder.CurrentBuild` context, `BuildOverrides`, and `BuildSizeAnalyzer` scripting APIs.
9. Single `CommandLineBuild.Run` CI entry point supporting GameCI arguments and GitHub outputs.
10. `Project Settings > Auto Build Pipeline` inspector previewing resolved release and preview paths.

Detailed about features - see [USAGE.md](Documentation/USAGE.md). How Android signing works - see [SIGNING.md](Documentation/SIGNING.md). How to build in CI - see [CI.md](Documentation/CI.md). How the package is tested - see [TESTING.md](Documentation/TESTING.md).

### Requirements

1. Unity `2021.3` LTS or newer, including `2022.3` LTS and Unity `6`.
2. Build Support module installed for each target platform built.
3. Zero external package dependencies; optional `git` on `PATH` records commit hashes.

### Limitations

1. Builds the active platform; switch via `Build > Switch Platform` or Unity's build window first.
2. iOS and console targets are not supported yet.
3. One `PlayerSettings.bundleVersion` is shared across platforms.
4. Visual Studio solution and Xcode project export checkboxes must remain off.

### How to install

1. In Unity, open `Window > Package Manager > + > Add package from git URL...` and enter `https://github.com/reromanlee/AutoBuildPipeline.git?path=/UnityPackage#1.1.0` (drop `#1.1.0` to track `main`).
2. Or add the git URL directly to `Packages/manifest.json`:

   ```json
   {
     "dependencies": {
       "com.reromanlee.autobuildpipeline": "https://github.com/reromanlee/AutoBuildPipeline.git?path=/UnityPackage#1.1.0"
     }
   }
   ```

3. Or download `com.reromanlee.autobuildpipeline-1.1.0.tgz` from the [latest release](https://github.com/reromanlee/AutoBuildPipeline/releases/latest) and choose `+ > Add package from tarball...` in Package Manager.

### How to use

Set a `major.minor.patch` version once in `Player Settings > Other Settings` (for example `1.0.0`), then build the active platform from the `Build` menu:

| Menu item | Version from `1.6.3 (7)` | Result |
| --- | --- | --- |
| Patch Release | `1.6.4 (8)`, saved | `Builds/Android/com.company.app-1.6.4-8/com.company.app-1.6.4-8.aab` |
| Minor Release | `1.7.0 (8)`, saved | Release folder named after the new minor version |
| Major Release | `2.0.0 (8)`, saved | Release folder named after the new major version |
| Exact Release | `1.6.3 (7)`, unchanged | Rebuilds the current version, for example on a second platform |
| Preview and Run | `1.6.4-dev+261101.1432`, temporary | Builds into `...-dev` and launches immediately |
| Preview | `1.6.4-dev+261101.1432`, temporary | Builds into `...-dev` without launching |

`Build > Settings...` opens `Project Settings > Auto Build Pipeline` to configure output patterns, preview labels, Android `.aab`/`.apk` format and debug symbols, and WebGL Brotli release optimization and byte budgets. Every menu action can be bound in `Edit > Shortcuts > Main Menu > Build`.

In batchmode CI, invoke `CommandLineBuild.Run` without dialogs and with a non-zero exit code on build or hard-cap failure:

```bash
Unity -batchmode -quit -projectPath . -buildTarget WebGL \
  -executeMethod reromanlee.AutoBuildPipeline.Editor.CommandLineBuild.Run -buildType exact
```

From editor scripts, invoke `AutoBuilder.Build` and `BuildSizeAnalyzer.AnalyzeDirectory`:

```csharp
using reromanlee.AutoBuildPipeline.Editor;

AutoBuilder.Build(BuildRequest.ExactRelease, new BuildOverrides
{
    PlayerLocation = "Builds/WebGL/Site",
    IsUnattended = true
});
```

Detailed about usage - see [USAGE.md](Documentation/USAGE.md).

### License

Made by Roman Likhadievski (reromanlee.com).

Licensed under MIT - see [LICENSE.md](LICENSE.md).
