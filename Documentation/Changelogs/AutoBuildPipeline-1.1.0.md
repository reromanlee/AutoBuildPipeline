### What's new

1. WebGL release shipping settings in `AutoBuildPipelineSettings` and `Project Settings > Auto Build Pipeline` (`WebGLCompressionFormat.Brotli` default, `IsWebGLDecompressionFallbackEnabled` off, and `IsWebGLReleaseSizeOptimizationEnabled` applying `stripEngineCode`, `ManagedStrippingLevel.High`, `Il2CppCodeGeneration.OptimizeSize`, `Il2CppCompilerConfiguration.Master`, `WebGLDebugSymbolMode.Off`, and `WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly`) applied on WebGL releases, left untouched on previews, and restored crash-safely via `BuildSettingsRestorePoint`.
2. Automatic removal of `*_DoNotShip` directories inside built WebGL site folders after release builds (`IsWebGLDoNotShipCleanupEnabled`, enabled by default).
3. Recursive on-disk build size analyzer (`BuildSizeAnalyzer`, `BuildSizeReportData`, `BuildSizeFileEntry`, and `BuildSizeReportFile`) writing `build-size-report.json` next to `build-info.json` on directory and WebGL builds, recording exact on-disk `TotalSizeBytes` in `build-info.json` instead of `BuildSummary.totalSize`, separating initial boot bytes from `StreamingAssets/` payloads, and enforcing optional soft (`WebGLInitialBootBudgetBytes`, `WebGLTotalSizeBudgetBytes`) and hard (`WebGLHardFailSizeBytes`) byte caps.
4. Configurable release folder, preview folder, and player file name patterns in `Project Settings > Auto Build Pipeline` with tokens (`{name}`, `{product}`, `{identifier}`, `{version}`, `{code}`, `{platform}`, `{label}`, `{date}`, `{time}`), cross-platform sanitization, and collision checks.
5. Configurable Android native debug symbols for releases (`Off`, `Public`, or `Debugging`, defaulting to `Public`) across Unity `2021.3`, `2022.3`, and Unity `6`, with crash-safe restore afterwards.
6. `AutoBuilder.CurrentBuild` (`BuildContext`), `AutoBuilder.CurrentRequest`, and public `BuildOverrides` so Unity build callbacks (`IPreprocessBuildWithReport`, `IPostprocessBuildWithReport`) and custom editor scripts can inspect active builds and pass custom player paths or unattended execution options.
7. `Build > Switch Platform` submenu for Android, WebGL, Windows, macOS, and Linux with active-platform checkmarks, installed-module checks, and confirmation before switching.
8. GitHub Actions CI covering Unity `2021.3`, `2022.3`, `6000.0`, and `6000.6` with NUnit XML verification, C# zero-warning checks, tree-SHA gating, and scheduled cache/artifact cleanup.

### Bugfixes

1. Android release builds (`.apk` and `.aab`) now build with Unity's debug keystore when Custom Keystore is disabled in Player Settings, logging a warning (and noting Google Play rejects debug-signed App Bundles) instead of blocking projects without a keystore.
