using NUnit.Framework;
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;

namespace reromanlee.AutoBuildPipeline.Editor.Tests
{
    public sealed class WebGlBuildAnalysisTests
    {
        private string _tempDirectory;
        private WebGLCompressionFormat _previousCompression;
        private bool _previousFallback;
        private bool _previousSizeOptimization;
        private bool _previousDoNotShipCleanup;
        private long _previousInitialBootBudget;
        private long _previousTotalBudget;
        private long _previousHardFailLimit;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "AutoBuildPipelineWebGlTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);

            AutoBuildPipelineSettings settings = AutoBuildPipelineSettings.instance;
            _previousCompression = settings.WebGLReleaseCompression;
            _previousFallback = settings.IsWebGLDecompressionFallbackEnabled;
            _previousSizeOptimization = settings.IsWebGLReleaseSizeOptimizationEnabled;
            _previousDoNotShipCleanup = settings.IsWebGLDoNotShipCleanupEnabled;
            _previousInitialBootBudget = settings.WebGLInitialBootBudgetBytes;
            _previousTotalBudget = settings.WebGLTotalSizeBudgetBytes;
            _previousHardFailLimit = settings.WebGLHardFailSizeBytes;
        }

        [TearDown]
        public void TearDown()
        {
            AutoBuildPipelineSettings settings = AutoBuildPipelineSettings.instance;
            settings.SetWebGLReleaseCompression(_previousCompression, isSaved: false);
            settings.SetWebGLDecompressionFallbackEnabled(_previousFallback, isSaved: false);
            settings.SetWebGLReleaseSizeOptimizationEnabled(_previousSizeOptimization, isSaved: false);
            settings.SetWebGLDoNotShipCleanupEnabled(_previousDoNotShipCleanup, isSaved: false);
            settings.SetWebGLInitialBootBudgetBytes(_previousInitialBootBudget, isSaved: false);
            settings.SetWebGLTotalSizeBudgetBytes(_previousTotalBudget, isSaved: false);
            settings.SetWebGLHardFailSizeBytes(_previousHardFailLimit, isSaved: false);

            if (!string.IsNullOrEmpty(_tempDirectory) && Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
        }

        [Test]
        public void SettingsExposeWebGLDefaultsAndClampNegativeBudgets()
        {
            AutoBuildPipelineSettings settings = AutoBuildPipelineSettings.instance;
            Assert.That(settings.WebGLReleaseCompression, Is.EqualTo(WebGLCompressionFormat.Brotli));
            Assert.That(settings.IsWebGLDecompressionFallbackEnabled, Is.False);
            Assert.That(settings.IsWebGLReleaseSizeOptimizationEnabled, Is.True);
            Assert.That(settings.IsWebGLDoNotShipCleanupEnabled, Is.True);

            settings.SetWebGLInitialBootBudgetBytes(-500L, isSaved: false);
            settings.SetWebGLTotalSizeBudgetBytes(8388608L, isSaved: false);
            settings.SetWebGLHardFailSizeBytes(10485760L, isSaved: false);

            Assert.That(settings.WebGLInitialBootBudgetBytes, Is.EqualTo(0L));
            Assert.That(settings.WebGLTotalSizeBudgetBytes, Is.EqualTo(8388608L));
            Assert.That(settings.WebGLHardFailSizeBytes, Is.EqualTo(10485760L));
        }

        [Test]
        public void PostBuildRemovesDoNotShipFoldersOnlyOnEnabledReleases()
        {
            string siteFolder = Path.Combine(_tempDirectory, "Site");
            WriteDummyFile(Path.Combine(siteFolder, "index.html"), 256);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "App.wasm.br"), 1024);
            WriteDummyFile(Path.Combine(siteFolder, "App_BurstDebugInformation_DoNotShip", "burst.txt"), 4096);
            WriteDummyFile(Path.Combine(siteFolder, "Nested", "Il2Cpp_DoNotShip", "Child_DoNotShip", "symbols.bin"), 2048);

            Assert.That(BuildPlatforms.TryGet(BuildTarget.WebGL, out BuildPlatform webGL), Is.True);

            BuildPlan previewPlan = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.Preview,
                PlayerLocation = siteFolder,
                IsWebGLDoNotShipCleanupEnabled = true
            };
            webGL.PostBuild(previewPlan);
            Assert.That(Directory.Exists(Path.Combine(siteFolder, "App_BurstDebugInformation_DoNotShip")), Is.True);

            BuildPlan disabledCleanupRelease = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.PatchRelease,
                PlayerLocation = siteFolder,
                IsWebGLDoNotShipCleanupEnabled = false
            };
            webGL.PostBuild(disabledCleanupRelease);
            Assert.That(Directory.Exists(Path.Combine(siteFolder, "App_BurstDebugInformation_DoNotShip")), Is.True);

            BuildPlan releasePlan = new BuildPlan
            {
                Platform = webGL,
                Request = BuildRequest.PatchRelease,
                PlayerLocation = siteFolder,
                IsWebGLDoNotShipCleanupEnabled = true
            };
            webGL.PostBuild(releasePlan);

            Assert.That(Directory.Exists(Path.Combine(siteFolder, "App_BurstDebugInformation_DoNotShip")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(siteFolder, "Nested", "Il2Cpp_DoNotShip")), Is.False);
            Assert.That(File.Exists(Path.Combine(siteFolder, "index.html")), Is.True);
            Assert.That(File.Exists(Path.Combine(siteFolder, "Build", "App.wasm.br")), Is.True);
        }

        [Test]
        public void AnalyzeDirectorySeparatesBootFromStreamingAssetsAndExcludesReportMetadata()
        {
            string siteFolder = Path.Combine(_tempDirectory, "PocketRaftWebGL");
            WriteDummyFile(Path.Combine(siteFolder, "index.html"), 1200);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "Game.loader.js"), 4000);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "Game.wasm.br"), 200000);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "Game.data.br"), 50000);
            WriteDummyFile(Path.Combine(siteFolder, "TemplateData", "style.css"), 800);
            WriteDummyFile(Path.Combine(siteFolder, "StreamingAssets", "Packs", "pack-manifest.json"), 300);
            WriteDummyFile(Path.Combine(siteFolder, "StreamingAssets", "Packs", "stations.bundle"), 15000);
            WriteDummyFile(Path.Combine(siteFolder, "StreamingAssets", "Packs", "outfits.bundle"), 25000);
            WriteDummyFile(Path.Combine(siteFolder, "StreamingAssets", "Packs", "outfits.bundle.manifest"), 200);
            WriteDummyFile(Path.Combine(siteFolder, BuildInfoFile.FileName), 999);
            WriteDummyFile(Path.Combine(siteFolder, BuildSizeReportFile.FileName), 888);

            BuildSizeReportData report = BuildSizeAnalyzer.AnalyzeDirectory(
                siteFolder,
                initialBootTargetBytes: 300000L,
                totalTargetBytes: 500000L,
                hardFailTotalBytes: 1000000L);

            Assert.That(report.InitialBootBytes, Is.EqualTo(256000L));
            Assert.That(report.StreamingAssetsBytes, Is.EqualTo(40500L));
            Assert.That(report.TotalSizeBytes, Is.EqualTo(296500L));
            Assert.That(report.StreamingPackCount, Is.EqualTo(2));
            Assert.That(report.IsWithinInitialBootBudget, Is.True);
            Assert.That(report.IsWithinTotalSizeBudget, Is.True);
            Assert.That(report.IsWithinHardFailLimit, Is.True);
            Assert.That(report.Files.Length, Is.EqualTo(9));
            Assert.That(report.Files[0].Path, Is.EqualTo("Build/Game.data.br"));
            Assert.That(report.Files[0].SizeInBytes, Is.EqualTo(50000L));

            for (int index = 0; index < report.Files.Length; index++)
            {
                Assert.That(report.Files[index].Path, Does.Not.Contain("\\"));
                Assert.That(report.Files[index].Path, Does.Not.EndWith(BuildInfoFile.FileName));
                Assert.That(report.Files[index].Path, Does.Not.EndWith(BuildSizeReportFile.FileName));
            }
        }

        [Test]
        public void AnalyzeDirectoryEvaluatesSoftBudgetsAndEnforcesHardFailLimit()
        {
            string siteFolder = Path.Combine(_tempDirectory, "OverBudgetSite");
            WriteDummyFile(Path.Combine(siteFolder, "index.html"), 1000);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "Game.wasm.br"), 4000);
            WriteDummyFile(Path.Combine(siteFolder, "StreamingAssets", "Packs", "world.bundle"), 3000);

            BuildSizeReportData exceeded = BuildSizeAnalyzer.AnalyzeDirectory(
                siteFolder,
                initialBootTargetBytes: 4500L,
                totalTargetBytes: 7000L,
                hardFailTotalBytes: 7500L);

            Assert.That(exceeded.InitialBootBytes, Is.EqualTo(5000L));
            Assert.That(exceeded.StreamingAssetsBytes, Is.EqualTo(3000L));
            Assert.That(exceeded.TotalSizeBytes, Is.EqualTo(8000L));
            Assert.That(exceeded.IsWithinInitialBootBudget, Is.False);
            Assert.That(exceeded.IsWithinTotalSizeBudget, Is.False);
            Assert.That(exceeded.IsWithinHardFailLimit, Is.False);
            Assert.Throws<BuildFailedException>(() => BuildSizeAnalyzer.EnsureWithinHardFailLimit(exceeded));

            BuildSizeReportData disabledBudgets = BuildSizeAnalyzer.AnalyzeDirectory(siteFolder);
            Assert.That(disabledBudgets.IsWithinInitialBootBudget, Is.True);
            Assert.That(disabledBudgets.IsWithinTotalSizeBudget, Is.True);
            Assert.That(disabledBudgets.IsWithinHardFailLimit, Is.True);
            Assert.DoesNotThrow(() => BuildSizeAnalyzer.EnsureWithinHardFailLimit(disabledBudgets));
        }

        [Test]
        public void BuildSizeReportFileWritesAndReadsLfJsonNextToBuildInfo()
        {
            string buildFolder = Path.Combine(_tempDirectory, "Builds", "WebGL", "My Game-1.1.0");
            string siteFolder = Path.Combine(buildFolder, "My Game");
            WriteDummyFile(Path.Combine(siteFolder, "index.html"), 512);
            WriteDummyFile(Path.Combine(siteFolder, "Build", "My Game.wasm.br"), 2048);

            string expectedReportPath = Path.Combine(Path.GetFullPath(buildFolder), BuildSizeReportFile.FileName);
            Assert.That(BuildSizeReportFile.GetPath(siteFolder), Is.EqualTo(expectedReportPath));
            Assert.That(Path.GetDirectoryName(expectedReportPath), Is.EqualTo(Path.GetDirectoryName(BuildInfoFile.GetPath(siteFolder))));

            BuildSizeReportData source = BuildSizeAnalyzer.AnalyzeDirectory(siteFolder, 4096L, 8192L, 16384L);
            string writtenPath = BuildSizeReportFile.WriteReport(expectedReportPath, source);

            Assert.That(writtenPath, Is.EqualTo(expectedReportPath));
            Assert.That(File.Exists(writtenPath), Is.True);

            byte[] rawBytes = File.ReadAllBytes(writtenPath);
            Assert.That(rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF, Is.False);
            string rawText = Encoding.UTF8.GetString(rawBytes);
            Assert.That(rawText, Does.Not.Contain("\r\n"));
            Assert.That(rawText, Does.EndWith("\n"));

            BuildSizeReportData restored = BuildSizeReportFile.ReadReport(writtenPath);
            Assert.That(restored.InitialBootBytes, Is.EqualTo(2560L));
            Assert.That(restored.StreamingAssetsBytes, Is.EqualTo(0L));
            Assert.That(restored.TotalSizeBytes, Is.EqualTo(2560L));
            Assert.That(restored.InitialBootBudgetBytes, Is.EqualTo(4096L));
            Assert.That(restored.TotalSizeBudgetBytes, Is.EqualTo(8192L));
            Assert.That(restored.HardFailSizeBytes, Is.EqualTo(16384L));
            Assert.That(restored.IsWithinInitialBootBudget, Is.True);
            Assert.That(restored.IsWithinTotalSizeBudget, Is.True);
            Assert.That(restored.IsWithinHardFailLimit, Is.True);
            Assert.That(restored.Files.Length, Is.EqualTo(2));
            Assert.That(restored.Files[0].Path, Is.EqualTo("Build/My Game.wasm.br"));
            Assert.That(restored.Files[0].SizeInBytes, Is.EqualTo(2048L));
            Assert.That(restored.Files[1].Path, Is.EqualTo("index.html"));
            Assert.That(restored.Files[1].SizeInBytes, Is.EqualTo(512L));
        }

        private static void WriteDummyFile(string filePath, int byteCount)
        {
            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            byte[] bytes = new byte[byteCount];
            for (int index = 0; index < byteCount; index++)
            {
                bytes[index] = (byte)(index & 0x7F);
            }

            File.WriteAllBytes(filePath, bytes);
        }
    }
}
