using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace reromanlee.AutoBuildPipeline.Editor.Tests
{
    public sealed class BuildSettingsRestorePointTests
    {
        private string _bundleVersion;
        private int _versionCode;
        private bool _isDevelopment;
        private bool _isAppBundle;
        private string _keystoreName;
        private bool _hasDebugSymbols;
        private AndroidDebugSymbols _debugSymbols;

        private WebGLCompressionFormat _webGLCompression;
        private bool _webGLDecompressionFallback;
        private bool _stripEngineCode;
        private ManagedStrippingLevel _webGLManagedStripping;
        private Il2CppCodeGeneration _webGLIl2CppCodeGeneration;
        private Il2CppCompilerConfiguration _webGLIl2CppCompilerConfiguration;
        private WebGLDebugSymbolMode _webGLDebugSymbolMode;
        private WebGLExceptionSupport _webGLExceptionSupport;

        [SetUp]
        public void RememberSettings()
        {
            _bundleVersion = PlayerSettings.bundleVersion;
            _versionCode = PlayerSettings.Android.bundleVersionCode;
            _isDevelopment = EditorUserBuildSettings.development;
            _isAppBundle = EditorUserBuildSettings.buildAppBundle;
            _keystoreName = PlayerSettings.Android.keystoreName;
            _hasDebugSymbols = AndroidDebugSymbolsUtility.TryRead(out _debugSymbols);

            _webGLCompression = PlayerSettings.WebGL.compressionFormat;
            _webGLDecompressionFallback = PlayerSettings.WebGL.decompressionFallback;
            _stripEngineCode = PlayerSettings.stripEngineCode;
            _webGLManagedStripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL);
            _webGLIl2CppCodeGeneration = WebGLPlatform.GetIl2CppCodeGeneration();
            _webGLIl2CppCompilerConfiguration = PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL);
            _webGLDebugSymbolMode = PlayerSettings.WebGL.debugSymbolMode;
            _webGLExceptionSupport = PlayerSettings.WebGL.exceptionSupport;
        }

        [TearDown]
        public void RestoreSettings()
        {
            PlayerSettings.bundleVersion = _bundleVersion;
            PlayerSettings.Android.bundleVersionCode = _versionCode;
            EditorUserBuildSettings.development = _isDevelopment;
            EditorUserBuildSettings.buildAppBundle = _isAppBundle;
            PlayerSettings.Android.keystoreName = _keystoreName;
            if (_hasDebugSymbols)
            {
                AndroidDebugSymbolsUtility.TryWrite(_debugSymbols);
            }

            PlayerSettings.WebGL.compressionFormat = _webGLCompression;
            PlayerSettings.WebGL.decompressionFallback = _webGLDecompressionFallback;
            PlayerSettings.stripEngineCode = _stripEngineCode;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, _webGLManagedStripping);
            WebGLPlatform.SetIl2CppCodeGeneration(_webGLIl2CppCodeGeneration);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, _webGLIl2CppCompilerConfiguration);
            PlayerSettings.WebGL.debugSymbolMode = _webGLDebugSymbolMode;
            PlayerSettings.WebGL.exceptionSupport = _webGLExceptionSupport;
        }

        [Test]
        public void RestoreRevertsEverything()
        {
            // Project starts at 1.6.3 (7), not a development build, packaged as an APK.
            ApplyProjectState();
            BuildSettingsRestorePoint restorePoint = BuildSettingsRestorePoint.Create(GetAndroid());

            // A preview changes every setting temporarily.
            ApplyBuildState();
            restorePoint.Restore(isVersionKept: false);

            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("1.6.3"));
            Assert.That(PlayerSettings.Android.bundleVersionCode, Is.EqualTo(7));
            Assert.That(EditorUserBuildSettings.development, Is.False);
            Assert.That(EditorUserBuildSettings.buildAppBundle, Is.False);
            Assert.That(PlayerSettings.Android.keystoreName, Is.EqualTo("../app.keystore"));
            if (_hasDebugSymbols)
            {
                Assert.That(AndroidDebugSymbolsUtility.TryRead(out AndroidDebugSymbols restoredSymbols), Is.True);
                Assert.That(restoredSymbols, Is.EqualTo(AndroidDebugSymbols.Off));
            }
        }

        [Test]
        public void RestoreKeepsReleasedVersion()
        {
            ApplyProjectState();
            BuildSettingsRestorePoint restorePoint = BuildSettingsRestorePoint.Create(GetAndroid());

            // A release changes the version to 1.6.4 (8) and keeps it.
            ApplyBuildState();
            restorePoint.Restore(isVersionKept: true);

            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("1.6.4"));
            Assert.That(PlayerSettings.Android.bundleVersionCode, Is.EqualTo(8));
            Assert.That(EditorUserBuildSettings.buildAppBundle, Is.False);
            Assert.That(PlayerSettings.Android.keystoreName, Is.EqualTo("../app.keystore"));
            if (_hasDebugSymbols)
            {
                Assert.That(AndroidDebugSymbolsUtility.TryRead(out AndroidDebugSymbols restoredSymbols), Is.True);
                Assert.That(restoredSymbols, Is.EqualTo(AndroidDebugSymbols.Off));
            }
        }

        [TestCase(AndroidDebugSymbols.Off)]
        [TestCase(AndroidDebugSymbols.Public)]
        [TestCase(AndroidDebugSymbols.Debugging)]
        public void AndroidDebugSymbolsRoundTrip(AndroidDebugSymbols level)
        {
            if (!_hasDebugSymbols)
            {
                Assert.Ignore("Android Build Support is not installed in this editor.");
            }

            Assert.That(AndroidDebugSymbolsUtility.TryWrite(level), Is.True);
            Assert.That(AndroidDebugSymbolsUtility.TryRead(out AndroidDebugSymbols actual), Is.True);
            Assert.That(actual, Is.EqualTo(level));
        }

        [Test]
        public void WebGLReleaseAppliesShippingSettingsAndRestoresFromJsonSnapshot()
        {
            ApplyUnoptimizedWebGLProjectState();
            BuildPlatform webGL = GetWebGL();
            BuildSettingsRestorePoint captured = BuildSettingsRestorePoint.Create(webGL);
            BuildSettingsRestorePoint deserialized = JsonUtility.FromJson<BuildSettingsRestorePoint>(JsonUtility.ToJson(captured));

            BuildPlan releasePlan = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.PatchRelease,
                VersionName = "1.1.0",
                WebGLReleaseCompression = WebGLCompressionFormat.Brotli,
                IsWebGLDecompressionFallbackEnabled = false,
                IsWebGLReleaseSizeOptimizationEnabled = true
            };

            Assert.That(webGL.TryPrepare(releasePlan, new BuildOverrides()), Is.True);
            PlayerSettings.bundleVersion = "1.1.0";

            Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Brotli));
            Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.False);
            Assert.That(PlayerSettings.stripEngineCode, Is.True);
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), Is.EqualTo(ManagedStrippingLevel.High));
            Assert.That(WebGLPlatform.GetIl2CppCodeGeneration(), Is.EqualTo(Il2CppCodeGeneration.OptimizeSize));
            Assert.That(PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL), Is.EqualTo(Il2CppCompilerConfiguration.Master));
            Assert.That(PlayerSettings.WebGL.debugSymbolMode, Is.EqualTo(WebGLDebugSymbolMode.Off));
            Assert.That(PlayerSettings.WebGL.exceptionSupport, Is.EqualTo(WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly));

            deserialized.Restore(isVersionKept: true);

            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("1.1.0"));
            Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Disabled));
            Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.True);
            Assert.That(PlayerSettings.stripEngineCode, Is.False);
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), Is.EqualTo(ManagedStrippingLevel.Low));
            Assert.That(WebGLPlatform.GetIl2CppCodeGeneration(), Is.EqualTo(Il2CppCodeGeneration.OptimizeSpeed));
            Assert.That(PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL), Is.EqualTo(Il2CppCompilerConfiguration.Debug));
            Assert.That(PlayerSettings.WebGL.debugSymbolMode, Is.EqualTo(WebGLDebugSymbolMode.Embedded));
            Assert.That(PlayerSettings.WebGL.exceptionSupport, Is.EqualTo(WebGLExceptionSupport.FullWithoutStacktrace));
        }

        [Test]
        public void WebGLPreviewLeavesPlayerSettingsUntouched()
        {
            ApplyUnoptimizedWebGLProjectState();
            BuildPlatform webGL = GetWebGL();
            BuildPlan previewPlan = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.Preview,
                VersionName = "1.1.0-dev+261217.1200",
                WebGLReleaseCompression = WebGLCompressionFormat.Brotli,
                IsWebGLDecompressionFallbackEnabled = false,
                IsWebGLReleaseSizeOptimizationEnabled = true
            };

            Assert.That(webGL.TryPrepare(previewPlan, new BuildOverrides()), Is.True);

            Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Disabled));
            Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.True);
            Assert.That(PlayerSettings.stripEngineCode, Is.False);
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), Is.EqualTo(ManagedStrippingLevel.Low));
            Assert.That(WebGLPlatform.GetIl2CppCodeGeneration(), Is.EqualTo(Il2CppCodeGeneration.OptimizeSpeed));
            Assert.That(PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL), Is.EqualTo(Il2CppCompilerConfiguration.Debug));
            Assert.That(PlayerSettings.WebGL.debugSymbolMode, Is.EqualTo(WebGLDebugSymbolMode.Embedded));
            Assert.That(PlayerSettings.WebGL.exceptionSupport, Is.EqualTo(WebGLExceptionSupport.FullWithoutStacktrace));
        }

        [Test]
        public void WebGLReleaseHonorsDisabledSizeOptimizationFlag()
        {
            ApplyUnoptimizedWebGLProjectState();
            BuildPlatform webGL = GetWebGL();
            BuildSettingsRestorePoint restorePoint = BuildSettingsRestorePoint.Create(webGL);
            BuildPlan releasePlan = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.ExactRelease,
                VersionName = "1.0.0",
                WebGLReleaseCompression = WebGLCompressionFormat.Gzip,
                IsWebGLDecompressionFallbackEnabled = true,
                IsWebGLReleaseSizeOptimizationEnabled = false
            };

            Assert.That(webGL.TryPrepare(releasePlan, new BuildOverrides()), Is.True);

            Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Gzip));
            Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.True);
            Assert.That(PlayerSettings.stripEngineCode, Is.False);
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), Is.EqualTo(ManagedStrippingLevel.Low));

            restorePoint.Restore(isVersionKept: false);
            Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Disabled));
        }

        private static void ApplyProjectState()
        {
            PlayerSettings.bundleVersion = "1.6.3";
            PlayerSettings.Android.bundleVersionCode = 7;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.keystoreName = "../app.keystore";
            AndroidDebugSymbolsUtility.TryWrite(AndroidDebugSymbols.Off);
        }

        private static void ApplyBuildState()
        {
            PlayerSettings.bundleVersion = "1.6.4";
            PlayerSettings.Android.bundleVersionCode = 8;
            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.keystoreName = "C:/Keys/app.keystore";
            AndroidDebugSymbolsUtility.TryWrite(AndroidDebugSymbols.Public);
        }

        private static void ApplyUnoptimizedWebGLProjectState()
        {
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            WebGLPlatform.SetIl2CppCodeGeneration(Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Debug);
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Embedded;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
        }

        private static BuildPlatform GetAndroid()
        {
            Assert.That(BuildPlatforms.TryGet(BuildTarget.Android, out BuildPlatform platform), Is.True);
            return platform;
        }

        private static BuildPlatform GetWebGL()
        {
            Assert.That(BuildPlatforms.TryGet(BuildTarget.WebGL, out BuildPlatform platform), Is.True);
            return platform;
        }
    }
}
