using System.IO;
using UnityEditor;
using UnityEditor.Build;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// WebGL builds: a web folder named after the product inside the build folder,
    /// so <c>build-info.json</c> and <c>build-size-report.json</c> sit next to the site instead of being published with it.
    /// </summary>
    internal sealed class WebGLPlatform : BuildPlatform
    {
        public WebGLPlatform() : base(BuildTarget.WebGL, "WebGL", "WebGL")
        {
            // Every WebGL build uses the same target, name and folder.
        }

        /// <inheritdoc/>
        /// <remarks>Returns the site folder, e.g. <c>Builds/WebGL/My Game-1.6.0/My Game</c>.</remarks>
        public override string GetPlayerPath(string buildFolder, string buildName, string nameBase, string playerName, bool isAppBundle)
        {
            return Path.Combine(buildFolder, playerName ?? nameBase);
        }

        /// <inheritdoc/>
        public override void Capture(BuildSettingsRestorePoint restorePoint)
        {
            restorePoint.HasWebGLSettings = true;
            restorePoint.WebGLCompressionFormat = (int)PlayerSettings.WebGL.compressionFormat;
            restorePoint.WebGLDecompressionFallback = PlayerSettings.WebGL.decompressionFallback;
            restorePoint.StripEngineCode = PlayerSettings.stripEngineCode;
            restorePoint.WebGLManagedStrippingLevel = (int)PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL);
            restorePoint.WebGLIl2CppCodeGeneration = (int)GetIl2CppCodeGeneration();
            restorePoint.WebGLIl2CppCompilerConfiguration = (int)PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL);
            restorePoint.WebGLDebugSymbolMode = (int)PlayerSettings.WebGL.debugSymbolMode;
            restorePoint.WebGLExceptionSupport = (int)PlayerSettings.WebGL.exceptionSupport;
        }

        /// <inheritdoc/>
        public override bool TryPrepare(BuildPlan plan, BuildOverrides overrides)
        {
            if (!plan.Request.IsRelease)
            {
                return true;
            }

            if (PlayerSettings.WebGL.compressionFormat != plan.WebGLReleaseCompression)
            {
                PlayerSettings.WebGL.compressionFormat = plan.WebGLReleaseCompression;
            }

            if (PlayerSettings.WebGL.decompressionFallback != plan.IsWebGLDecompressionFallbackEnabled)
            {
                PlayerSettings.WebGL.decompressionFallback = plan.IsWebGLDecompressionFallbackEnabled;
            }

            if (plan.IsWebGLReleaseSizeOptimizationEnabled)
            {
                if (!PlayerSettings.stripEngineCode)
                {
                    PlayerSettings.stripEngineCode = true;
                }

                if (PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL) != ManagedStrippingLevel.High)
                {
                    PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
                }

                SetIl2CppCodeGeneration(Il2CppCodeGeneration.OptimizeSize);

                if (PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL) != Il2CppCompilerConfiguration.Master)
                {
                    PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Master);
                }

                if (PlayerSettings.WebGL.debugSymbolMode != WebGLDebugSymbolMode.Off)
                {
                    PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
                }

                if (PlayerSettings.WebGL.exceptionSupport != WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly)
                {
                    PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override void PostBuild(BuildPlan plan)
        {
            if (plan.Request.IsRelease && plan.IsWebGLDoNotShipCleanupEnabled)
            {
                BuildSizeAnalyzer.RemoveDoNotShipDirectories(plan.PlayerLocation);
            }
        }

        /// <inheritdoc/>
        public override void Restore(BuildSettingsRestorePoint restorePoint)
        {
            if (!restorePoint.HasWebGLSettings)
            {
                return;
            }

            WebGLCompressionFormat compression = (WebGLCompressionFormat)restorePoint.WebGLCompressionFormat;
            if (PlayerSettings.WebGL.compressionFormat != compression)
            {
                PlayerSettings.WebGL.compressionFormat = compression;
            }

            if (PlayerSettings.WebGL.decompressionFallback != restorePoint.WebGLDecompressionFallback)
            {
                PlayerSettings.WebGL.decompressionFallback = restorePoint.WebGLDecompressionFallback;
            }

            if (PlayerSettings.stripEngineCode != restorePoint.StripEngineCode)
            {
                PlayerSettings.stripEngineCode = restorePoint.StripEngineCode;
            }

            ManagedStrippingLevel strippingLevel = (ManagedStrippingLevel)restorePoint.WebGLManagedStrippingLevel;
            if (PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL) != strippingLevel)
            {
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, strippingLevel);
            }

            SetIl2CppCodeGeneration((Il2CppCodeGeneration)restorePoint.WebGLIl2CppCodeGeneration);

            Il2CppCompilerConfiguration compilerConfiguration = (Il2CppCompilerConfiguration)restorePoint.WebGLIl2CppCompilerConfiguration;
            if (PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL) != compilerConfiguration)
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, compilerConfiguration);
            }

            WebGLDebugSymbolMode debugSymbolMode = (WebGLDebugSymbolMode)restorePoint.WebGLDebugSymbolMode;
            if (PlayerSettings.WebGL.debugSymbolMode != debugSymbolMode)
            {
                PlayerSettings.WebGL.debugSymbolMode = debugSymbolMode;
            }

            WebGLExceptionSupport exceptionSupport = (WebGLExceptionSupport)restorePoint.WebGLExceptionSupport;
            if (PlayerSettings.WebGL.exceptionSupport != exceptionSupport)
            {
                PlayerSettings.WebGL.exceptionSupport = exceptionSupport;
            }
        }

        internal static Il2CppCodeGeneration GetIl2CppCodeGeneration()
        {
#if UNITY_2022_1_OR_NEWER
            return PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.WebGL);
#else
            return EditorUserBuildSettings.il2CppCodeGeneration;
#endif
        }

        internal static void SetIl2CppCodeGeneration(Il2CppCodeGeneration codeGeneration)
        {
#if UNITY_2022_1_OR_NEWER
            if (PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.WebGL) != codeGeneration)
            {
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, codeGeneration);
            }
#else
            if (EditorUserBuildSettings.il2CppCodeGeneration != codeGeneration)
            {
                EditorUserBuildSettings.il2CppCodeGeneration = codeGeneration;
            }
#endif
        }
    }
}
