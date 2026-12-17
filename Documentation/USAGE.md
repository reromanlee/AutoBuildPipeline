### Usage

`AutoBuildPipeline` builds the active platform like Unity's `Build` and `Build And Run` buttons without save dialogs, adding semantic versioning, Android vault signing, WebGL shipping optimization, crash-safe `PlayerSettings` rollback, and JSON build metadata and byte-budget reports.

### Supported platforms

| Platform | Release package | Build number | Run after building |
| --- | --- | --- | --- |
| Android | App Bundle (`.aab`) or APK | Version code, incremented by releases | Installs and launches on the selected device |
| WebGL | Compressed site folder | None | Serves the site locally and opens the browser |
| Windows | `.exe` with its data folder | None | Starts the player |
| macOS | `.app` bundle | Build number (`CFBundleVersion`), incremented by releases | Starts the player |
| Linux | `.x86_64` with its data folder | None | Starts the player |

Unsupported active targets disable the `Build` menu actions. Builds honor the active target in `Build Settings` (Unity `2021.3` and `2022.3`) or `Build Profiles` (Unity `6`), including custom build profiles. Use `Build > Switch Platform` to switch between Android, WebGL, Windows, macOS, and Linux after confirmation.

### Versions

The project version lives in `Player Settings > Other Settings > Version` in `major.minor.patch` format (such as `1.6.3`; `1.6` and `v1.6.3` parse as `1.6.0` and `1.6.3`).

1. `Patch Release`, `Minor Release`, and `Major Release` increment that component, reset lower components, and increment the platform build number: `1.6.3 (7)` becomes `1.6.4 (8)`, `1.7.0 (8)`, or `2.0.0 (8)`. The new version is saved only when the build succeeds.
2. `Exact Release` builds the current version and build number unchanged to rebuild an upload or ship the same release version on a second platform.
3. `Preview` and `Preview and Run` build the upcoming patch with a pre-release label, local timestamp, and short commit hash (`1.6.4-dev+261101.1432.3f2a9c1`) while keeping project settings unchanged. Previews honor the `Development Build` checkbox; releases never build as development players.

### Output folders

Builds default to `Builds/` inside the project root, organized by platform and per-build folder:

```text
Builds/
+-- Android/
|   +-- com.company.app-1.6.4-8/
|   |   +-- com.company.app-1.6.4-8.aab
|   |   +-- build-info.json
|   +-- com.company.app-dev/
|       +-- com.company.app-dev.apk
|       +-- build-info.json
+-- WebGL/
|   +-- My Game-1.6.4/
|       +-- My Game/              (index.html, Build/, TemplateData/, StreamingAssets/)
|       +-- build-info.json
|       +-- build-size-report.json
+-- Windows/
|   +-- My Game-1.6.4/            (My Game.exe, My Game_Data/, build-info.json)
+-- macOS/
|   +-- My Game-1.6.4-8/          (My Game.app, build-info.json, build-size-report.json)
+-- Linux/
    +-- My Game-1.6.4/            (My Game.x86_64, My Game_Data/, build-info.json)
```

1. Android defaults `{name}` to the application identifier; other platforms default `{name}` to the product name with cross-platform filename sanitization.
2. Customize folder and player names in `Project Settings > Auto Build Pipeline` using `{name}`, `{product}`, `{identifier}`, `{version}`, `{code}`, `{platform}`, `{label}`, `{date}` (`yyyy-MM-dd`), and `{time}` (`HHmm`). Empty optional tokens trim adjacent separators cleanly.
3. Release folder patterns require `{version}`; preview folder patterns require `{label}` and reject collisions with release folders. Path separators (`/`, `\`) and `..` are rejected.
4. Existing build folders move aside to `<folder>.previous`, delete on success, and restore automatically on failure, cancellation, or WebGL hard-cap overflow.
5. WebGL sites sit in their own subfolder so sibling `build-info.json` and `build-size-report.json` metadata files are never deployed publicly with the web root.
6. `Build > Open Builds Folder` reveals the active platform output folder.

### build-info.json and build-size-report.json

Every successful build writes `build-info.json` next to the player or WebGL site folder. On directory outputs (such as WebGL site folders and macOS `.app` bundles), `SizeInBytes` records the actual recursive on-disk byte total instead of Unity's `BuildSummary.totalSize`, and `build-size-report.json` is written alongside `build-info.json`:

```json
{
    "InitialBootBytes": 6815744,
    "StreamingAssetsBytes": 524288,
    "TotalSizeBytes": 7340032,
    "StreamingPackCount": 4,
    "InitialBootBudgetBytes": 8388608,
    "TotalSizeBudgetBytes": 8388608,
    "HardFailSizeBytes": 10485760,
    "IsWithinInitialBootBudget": true,
    "IsWithinTotalSizeBudget": true,
    "IsWithinHardFailLimit": true,
    "Files": [
        {
            "Path": "Build/My Game.data.br",
            "SizeInBytes": 1363148
        },
        {
            "Path": "Build/My Game.wasm.br",
            "SizeInBytes": 5450548
        },
        {
            "Path": "index.html",
            "SizeInBytes": 2048
        }
    ]
}
```

`InitialBootBytes` sums `Build/`, `index.html`, `TemplateData/`, and other non-streaming site files; `StreamingAssetsBytes` sums files under `StreamingAssets/`; and `StreamingPackCount` counts non-manifest asset or bundle files under `StreamingAssets/`. Both `build-info.json` and `build-size-report.json` are excluded from measured totals.

### Settings

`Project Settings > Auto Build Pipeline` persists as text at `ProjectSettings/AutoBuildPipelineSettings.asset`:

| Setting | Default | Meaning |
| --- | --- | --- |
| Output Folder | `Builds` | Root directory for all builds, relative to the project root or absolute. |
| Release Folder Pattern | `{name}-{version}-{code}` | Single-segment release folder name under `<Output>/<Platform>/`; must contain `{version}`. |
| Preview Folder Pattern | `{name}-{label}` | Single-segment preview folder name under `<Output>/<Platform>/`; must contain `{label}`. |
| Player Name Pattern | `(blank)` | Optional player file or WebGL site folder name without extension; empty uses the platform default. |
| Preview Label | `dev` | Pre-release label (`[A-Za-z0-9.-]+`), such as `dev` or `beta.2`. |
| Confirm Releases | `true` | Prompts before editor-initiated releases showing the version transition. |
| Show Builds After Building | `true` | Reveals non-launched builds in Explorer or Finder during interactive sessions. |
| Android Release Format | `AppBundle` | Builds `.aab` App Bundles or `.apk` packages on Android releases; previews always build `.apk`. |
| Android Release Symbols | `Public` | Native debug symbols (`Off`, `Public`, `Debugging`) applied on Android releases and restored afterwards. |
| WebGL Release Compression | `Brotli` | `WebGLCompressionFormat` (`Brotli`, `Gzip`, `Disabled`) applied on WebGL releases and restored afterwards. |
| WebGL Decompression Fallback | `false` | Controls `PlayerSettings.WebGL.decompressionFallback` during WebGL releases. |
| WebGL Release Size Optimization | `true` | Enables `stripEngineCode`, `ManagedStrippingLevel.High`, `Il2CppCodeGeneration.OptimizeSize`, `Il2CppCompilerConfiguration.Master`, `WebGLDebugSymbolMode.Off`, and `WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly` during WebGL releases. |
| Clean WebGL `*_DoNotShip` Folders | `true` | Deletes `*_DoNotShip` directories inside the WebGL output folder after release builds. |
| WebGL Initial Boot Budget (B) | `0` | Optional soft warning budget in bytes for `InitialBootBytes` (`0` disables). |
| WebGL Total Size Budget (B) | `0` | Optional soft warning budget in bytes for `TotalSizeBytes` (`0` disables). |
| WebGL Hard Fail Limit (B) | `0` | Optional hard cap in bytes for `TotalSizeBytes` (`0` disables); exceeding it throws `BuildFailedException` and rolls back the release version. |

### What a build changes temporarily

Before mutating any editor state, `AutoBuilder` writes `Library/AutoBuildPipeline/RestorePoint.json` capturing `bundleVersion`, platform build number, `EditorUserBuildSettings.development`, Android packaging/keystore/symbol settings, and WebGL compression, fallback, engine/managed stripping, IL2CPP code generation and compiler configuration, debug symbols, and exception settings. Everything reverts in `finally` (except the saved version of a succeeded release) or automatically on the next editor startup after an interrupted process.

### Scripting

Call `AutoBuilder.Build` with optional `BuildOverrides`, and use `BuildSizeAnalyzer.AnalyzeDirectory` plus `BuildSizeReportFile.WriteReport` when post-build steps emit additional `StreamingAssets/` packs:

```csharp
using System.IO;
using reromanlee.AutoBuildPipeline.Editor;
using UnityEditor;

public static class WebGlReleaseRunner
{
    public static BuildSizeReportData BuildAndAudit(string outputDirectory)
    {
        AutoBuildPipelineSettings settings = AutoBuildPipelineSettings.instance;
        settings.SetWebGLInitialBootBudgetBytes(3670016L, isSaved: false);
        settings.SetWebGLTotalSizeBudgetBytes(8388608L, isSaved: false);
        settings.SetWebGLHardFailSizeBytes(10485760L, isSaved: false);

        AutoBuilder.Build(BuildRequest.ExactRelease, new BuildOverrides
        {
            PlayerLocation = outputDirectory,
            IsUnattended = true
        });

        BuildSizeReportData report = BuildSizeAnalyzer.AnalyzeDirectory(
            outputDirectory,
            initialBootTargetBytes: 3670016L,
            totalTargetBytes: 8388608L,
            hardFailTotalBytes: 10485760L);
        BuildSizeReportFile.WriteReport(Path.Combine(outputDirectory, BuildSizeReportFile.FileName), report);
        BuildSizeAnalyzer.EnsureWithinHardFailLimit(report);
        return report;
    }
}
```

Inside `IPreprocessBuildWithReport` and `IPostprocessBuildWithReport`, inspect `AutoBuilder.CurrentBuild` (`BuildContext`, null outside `AutoBuilder.Build`) or `AutoBuilder.CurrentRequest` to read `IsRelease`, `VersionName`, `BuildNumber`, `BuildFolder`, and `PlayerLocation`.

### Troubleshooting

1. `The version '...' in Player Settings is not in the 'major.minor.patch' format`: set `Player Settings > Version` to `1.0.0` or another three-part SemVer string.
2. `The active platform ... is not supported`: switch to Android, WebGL, Windows, macOS, or Linux via `Build > Switch Platform`.
3. `Could not replace '...'`: close any running player or file handle locking the target build folder and retry.
4. `WebGL build size ... exceeded hard fail limit`: inspect `build-size-report.json` to see per-file `Build/` and `StreamingAssets/` byte totals, or adjust `WebGL Hard Fail Limit (B)` in `Project Settings > Auto Build Pipeline`.
