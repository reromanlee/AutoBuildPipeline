using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// The <c>Project Settings &gt; Auto Build Pipeline</c> page. Besides the settings, it shows where the next release
    /// and preview of the active platform will be written, and why a build would fail before it is started.
    /// </summary>
    internal static class AutoBuildPipelineSettingsProvider
    {
        internal const string SettingsPath = "Project/Auto Build Pipeline";

        private const float LabelWidth = 240f;
        private const float BrowseButtonWidth = 72f;

        private static readonly GUIContent OutputFolderLabel = new GUIContent("Output Folder", "Root folder of all builds; each platform gets a subfolder. Relative paths start at the project folder.");
        private static readonly GUIContent ReleaseFolderPatternLabel = new GUIContent("Release Folder Pattern", "Folder name for releases under <Output>/<Platform>/. Must include {version}. Blank uses the default ({name}-{version}-{code}).");
        private static readonly GUIContent PreviewFolderPatternLabel = new GUIContent("Preview Folder Pattern", "Folder name for previews under <Output>/<Platform>/. Must include {label}. Blank uses the default ({name}-{label}).");
        private static readonly GUIContent PlayerNamePatternLabel = new GUIContent("Player Name Pattern", "Optional player file (or WebGL folder) name without extension. Leave blank for each platform's default.");
        private static readonly GUIContent PreviewLabelLabel = new GUIContent("Preview Label", "Pre-release label of preview versions, e.g. dev in 1.6.1-dev+251025.1432.");
        private static readonly GUIContent ReleaseConfirmationLabel = new GUIContent("Confirm Releases", "Asks before a release started from the editor, showing the version change.");
        private static readonly GUIContent BuildRevealLabel = new GUIContent("Show Builds After Building", "Opens the build in Explorer or Finder after a build that is not launched.");
        private static readonly GUIContent AndroidReleaseFormatLabel = new GUIContent("Android Release Format", "App Bundles are required by Google Play; APKs suit other stores and direct installs. Previews are always APKs.");
        private static readonly GUIContent AndroidReleaseSymbolsLabel = new GUIContent("Android Release Symbols", "Generates native debug symbols (e.g. symbols.zip) for Android releases and restores the editor setting afterwards. Previews leave the editor setting unchanged.");
        private static readonly GUIContent WebGLReleaseCompressionLabel = new GUIContent("WebGL Release Compression", "Compression format applied during WebGL release builds and restored afterwards. Previews leave the editor setting unchanged.");
        private static readonly GUIContent WebGLDecompressionFallbackLabel = new GUIContent("WebGL Decompression Fallback", "Embeds Unity's JavaScript decompression fallback during WebGL releases. Leave off when the host serves Brotli or Gzip headers.");
        private static readonly GUIContent WebGLReleaseSizeOptimizationLabel = new GUIContent("WebGL Release Size Optimization", "Applies engine stripping, High managed stripping, IL2CPP OptimizeSize + Master, debug symbols off, and explicit-only exceptions during WebGL releases, then restores project settings.");
        private static readonly GUIContent WebGLDoNotShipCleanupLabel = new GUIContent("Clean WebGL *_DoNotShip Folders", "Deletes *_DoNotShip directories inside the built WebGL folder after release builds.");
        private static readonly GUIContent WebGLInitialBootBudgetLabel = new GUIContent("WebGL Initial Boot Budget (B)", "Optional soft budget in bytes for initial WebGL boot files (Build/, index.html, TemplateData/). 0 disables the check.");
        private static readonly GUIContent WebGLTotalSizeBudgetLabel = new GUIContent("WebGL Total Size Budget (B)", "Optional soft budget in bytes for the full WebGL site including StreamingAssets/. 0 disables the check.");
        private static readonly GUIContent WebGLHardFailSizeLabel = new GUIContent("WebGL Hard Fail Limit (B)", "Optional hard limit in bytes for the full WebGL site. Exceeding a positive value fails the build. 0 disables the limit.");

        // The next build paths are planned once per layout pass rather than on every repaint.
        private static string _nextReleaseText;
        private static string _nextPreviewText;
        private static string _planningProblem;

        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                label = "Auto Build Pipeline",
                keywords = new HashSet<string>
                {
                    "Build",
                    "Release",
                    "Preview",
                    "Version",
                    "Output",
                    "Pattern",
                    "Folder",
                    "File Name",
                    "Android",
                    "App Bundle",
                    "Keystore",
                    "Symbols",
                    "Debug Symbols",
                    "WebGL",
                    "Brotli",
                    "Compression",
                    "Stripping",
                    "Budget",
                    "Size"
                },
                guiHandler = DrawSettings
            };
        }

        private static void DrawSettings(string searchContext)
        {
            AutoBuildPipelineSettings settings = AutoBuildPipelineSettings.instance;
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = LabelWidth;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(10f);
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawOutputSection(settings);
                    DrawVersionSection(settings);
                    DrawWorkflowSection(settings);
                    DrawAndroidSection(settings);
                    DrawWebGLSection(settings);
                }
            }

            EditorGUIUtility.labelWidth = previousLabelWidth;
        }

        private static void DrawOutputSection(AutoBuildPipelineSettings settings)
        {
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                string outputFolder = EditorGUILayout.DelayedTextField(OutputFolderLabel, settings.OutputFolder);
                if (outputFolder != settings.OutputFolder)
                {
                    settings.SetOutputFolder(outputFolder);
                }

                if (GUILayout.Button("Browse...", GUILayout.Width(BrowseButtonWidth)))
                {
                    string selectedFolder = EditorUtility.OpenFolderPanel("Output Folder", ProjectPaths.ToAbsolute(settings.OutputFolder), string.Empty);
                    if (!string.IsNullOrEmpty(selectedFolder))
                    {
                        settings.SetOutputFolder(ProjectPaths.ToProjectRelative(selectedFolder));
                    }

                    // The folder dialog interrupts the layout pass, so the rest of this frame is skipped.
                    GUIUtility.ExitGUI();
                }
            }

            string releaseFolderPattern = EditorGUILayout.DelayedTextField(ReleaseFolderPatternLabel, settings.ReleaseFolderPattern);
            if (releaseFolderPattern != settings.ReleaseFolderPattern)
            {
                settings.SetReleaseFolderPattern(releaseFolderPattern);
            }

            string previewFolderPattern = EditorGUILayout.DelayedTextField(PreviewFolderPatternLabel, settings.PreviewFolderPattern);
            if (previewFolderPattern != settings.PreviewFolderPattern)
            {
                settings.SetPreviewFolderPattern(previewFolderPattern);
            }

            string playerNamePattern = EditorGUILayout.DelayedTextField(PlayerNamePatternLabel, settings.PlayerNamePattern);
            if (playerNamePattern != settings.PlayerNamePattern)
            {
                settings.SetPlayerNamePattern(playerNamePattern);
            }

            EditorGUILayout.LabelField("Tokens: " + BuildNamePattern.SupportedTokensList, EditorStyles.wordWrappedMiniLabel);

            if (Event.current.type == EventType.Layout)
            {
                PlanNextBuilds();
            }

            if (_planningProblem != null)
            {
                EditorGUILayout.HelpBox(_planningProblem, MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox($"Next release: {_nextReleaseText}\nNext preview: {_nextPreviewText}", MessageType.None);
            }

            EditorGUILayout.Space();
        }

        private static void DrawVersionSection(AutoBuildPipelineSettings settings)
        {
            EditorGUILayout.LabelField("Versions", EditorStyles.boldLabel);
            string previewLabel = EditorGUILayout.DelayedTextField(PreviewLabelLabel, settings.PreviewLabel);
            if (previewLabel != settings.PreviewLabel)
            {
                settings.SetPreviewLabel(previewLabel);
            }

            if (!PreviewVersion.IsValidLabel(settings.PreviewLabel))
            {
                EditorGUILayout.HelpBox("Use letters, digits, hyphens and dots, e.g. dev or beta.2.", MessageType.Warning);
            }

            EditorGUILayout.Space();
        }

        private static void DrawWorkflowSection(AutoBuildPipelineSettings settings)
        {
            EditorGUILayout.LabelField("Workflow", EditorStyles.boldLabel);
            bool isReleaseConfirmationEnabled = EditorGUILayout.Toggle(ReleaseConfirmationLabel, settings.IsReleaseConfirmationEnabled);
            if (isReleaseConfirmationEnabled != settings.IsReleaseConfirmationEnabled)
            {
                settings.SetReleaseConfirmationEnabled(isReleaseConfirmationEnabled);
            }

            bool isBuildRevealEnabled = EditorGUILayout.Toggle(BuildRevealLabel, settings.IsBuildRevealEnabled);
            if (isBuildRevealEnabled != settings.IsBuildRevealEnabled)
            {
                settings.SetBuildRevealEnabled(isBuildRevealEnabled);
            }

            EditorGUILayout.Space();
        }

        private static void DrawAndroidSection(AutoBuildPipelineSettings settings)
        {
            EditorGUILayout.LabelField("Android", EditorStyles.boldLabel);
            AndroidReleaseFormat format = (AndroidReleaseFormat)EditorGUILayout.EnumPopup(AndroidReleaseFormatLabel, settings.AndroidReleaseFormat);
            if (format != settings.AndroidReleaseFormat)
            {
                settings.SetAndroidReleaseFormat(format);
            }

            AndroidDebugSymbols symbols = (AndroidDebugSymbols)EditorGUILayout.EnumPopup(AndroidReleaseSymbolsLabel, settings.AndroidReleaseSymbols);
            if (symbols != settings.AndroidReleaseSymbols)
            {
                settings.SetAndroidReleaseSymbols(symbols);
            }

            EditorGUILayout.Space();
        }

        private static void DrawWebGLSection(AutoBuildPipelineSettings settings)
        {
            EditorGUILayout.LabelField("WebGL", EditorStyles.boldLabel);
            WebGLCompressionFormat compression = (WebGLCompressionFormat)EditorGUILayout.EnumPopup(WebGLReleaseCompressionLabel, settings.WebGLReleaseCompression);
            if (compression != settings.WebGLReleaseCompression)
            {
                settings.SetWebGLReleaseCompression(compression);
            }

            bool isDecompressionFallback = EditorGUILayout.Toggle(WebGLDecompressionFallbackLabel, settings.IsWebGLDecompressionFallbackEnabled);
            if (isDecompressionFallback != settings.IsWebGLDecompressionFallbackEnabled)
            {
                settings.SetWebGLDecompressionFallbackEnabled(isDecompressionFallback);
            }

            bool isSizeOptimization = EditorGUILayout.Toggle(WebGLReleaseSizeOptimizationLabel, settings.IsWebGLReleaseSizeOptimizationEnabled);
            if (isSizeOptimization != settings.IsWebGLReleaseSizeOptimizationEnabled)
            {
                settings.SetWebGLReleaseSizeOptimizationEnabled(isSizeOptimization);
            }

            bool isDoNotShipCleanup = EditorGUILayout.Toggle(WebGLDoNotShipCleanupLabel, settings.IsWebGLDoNotShipCleanupEnabled);
            if (isDoNotShipCleanup != settings.IsWebGLDoNotShipCleanupEnabled)
            {
                settings.SetWebGLDoNotShipCleanupEnabled(isDoNotShipCleanup);
            }

            long initialBootBudget = Math.Max(0L, EditorGUILayout.LongField(WebGLInitialBootBudgetLabel, settings.WebGLInitialBootBudgetBytes));
            if (initialBootBudget != settings.WebGLInitialBootBudgetBytes)
            {
                settings.SetWebGLInitialBootBudgetBytes(initialBootBudget);
            }

            long totalSizeBudget = Math.Max(0L, EditorGUILayout.LongField(WebGLTotalSizeBudgetLabel, settings.WebGLTotalSizeBudgetBytes));
            if (totalSizeBudget != settings.WebGLTotalSizeBudgetBytes)
            {
                settings.SetWebGLTotalSizeBudgetBytes(totalSizeBudget);
            }

            long hardFailSize = Math.Max(0L, EditorGUILayout.LongField(WebGLHardFailSizeLabel, settings.WebGLHardFailSizeBytes));
            if (hardFailSize != settings.WebGLHardFailSizeBytes)
            {
                settings.SetWebGLHardFailSizeBytes(hardFailSize);
            }
        }

        private static void PlanNextBuilds()
        {
            _planningProblem = null;
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            if (!BuildPlatforms.TryGet(target, out BuildPlatform platform))
            {
                _planningProblem = $"The active platform {target} is not supported. Switch to {BuildPlatforms.SupportedNames} to build from the Build menu.";
                return;
            }

            try
            {
                // The commit only changes the preview version, never a path, so git is not asked on every layout pass.
                BuildInputs inputs = BuildInputs.Capture(platform, isCommitRead: false);
                BuildOverrides overrides = new BuildOverrides();
                BuildPlan release = BuildPlanner.Create(platform, BuildRequest.PatchRelease, overrides, inputs);
                BuildPlan preview = BuildPlanner.Create(platform, BuildRequest.Preview, overrides, inputs);
                _nextReleaseText = $"{release.DisplayVersion} -> {ProjectPaths.ToProjectRelative(release.PlayerLocation)}";
                _nextPreviewText = $"{preview.VersionName} -> {ProjectPaths.ToProjectRelative(preview.PlayerLocation)}";
            }
            catch (BuildFailedException exception)
            {
                _planningProblem = exception.Message;
            }
        }
    }
}
