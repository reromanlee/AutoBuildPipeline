using UnityEditor;
using UnityEngine;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// Project-wide build settings, edited in <c>Project Settings &gt; Auto Build Pipeline</c> and stored as text in
    /// <c>ProjectSettings/AutoBuildPipelineSettings.asset</c>, so every machine and CI builds the same way.
    /// Until the page is first changed, the file does not exist and the defaults apply.
    /// </summary>
    [FilePath("ProjectSettings/AutoBuildPipelineSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class AutoBuildPipelineSettings : ScriptableSingleton<AutoBuildPipelineSettings>
    {
        /// <summary>
        /// Default root folder of all builds, relative to the project folder.
        /// </summary>
        public const string DefaultOutputFolder = "Builds";

        /// <summary>
        /// Default pattern for release build folders.
        /// </summary>
        public const string DefaultReleaseFolderPattern = BuildNamePattern.DefaultReleaseFolderPattern;

        /// <summary>
        /// Default pattern for preview build folders.
        /// </summary>
        public const string DefaultPreviewFolderPattern = BuildNamePattern.DefaultPreviewFolderPattern;

        [SerializeField]
        private string _outputFolder = DefaultOutputFolder;

        [SerializeField]
        private string _releaseFolderPattern = DefaultReleaseFolderPattern;

        [SerializeField]
        private string _previewFolderPattern = DefaultPreviewFolderPattern;

        [SerializeField]
        private string _playerNamePattern = string.Empty;

        [SerializeField]
        private string _previewLabel = PreviewVersion.DefaultLabel;

        [SerializeField]
        private bool _isReleaseConfirmationEnabled = true;

        [SerializeField]
        private bool _isBuildRevealEnabled = true;

        [SerializeField]
        private AndroidReleaseFormat _androidReleaseFormat = AndroidReleaseFormat.AppBundle;

        [SerializeField]
        private AndroidDebugSymbols _androidReleaseSymbols = AndroidDebugSymbols.Public;

        [SerializeField]
        private WebGLCompressionFormat _webGLReleaseCompression = WebGLCompressionFormat.Brotli;

        [SerializeField]
        private bool _isWebGLDecompressionFallbackEnabled;

        [SerializeField]
        private bool _isWebGLReleaseSizeOptimizationEnabled = true;

        [SerializeField]
        private bool _isWebGLDoNotShipCleanupEnabled = true;

        [SerializeField]
        private long _webGLInitialBootBudgetBytes;

        [SerializeField]
        private long _webGLTotalSizeBudgetBytes;

        [SerializeField]
        private long _webGLHardFailSizeBytes;

        /// <summary>
        /// Root folder of all builds; each platform gets a subfolder, e.g. <c>Builds/Android</c>.
        /// Relative paths start at the project folder. Returns <see cref="DefaultOutputFolder"/> when blank.
        /// </summary>
        public string OutputFolder
        {
            get
            {
                return string.IsNullOrWhiteSpace(_outputFolder) ? DefaultOutputFolder : _outputFolder.Trim();
            }
        }

        /// <summary>
        /// Folder name pattern for release builds under <c>&lt;OutputFolder&gt;/&lt;Platform&gt;/</c>.
        /// Must include <c>{version}</c>. Returns <see cref="DefaultReleaseFolderPattern"/> when blank.
        /// </summary>
        public string ReleaseFolderPattern
        {
            get
            {
                return string.IsNullOrWhiteSpace(_releaseFolderPattern) ? DefaultReleaseFolderPattern : _releaseFolderPattern.Trim();
            }
        }

        /// <summary>
        /// Folder name pattern for preview builds under <c>&lt;OutputFolder&gt;/&lt;Platform&gt;/</c>.
        /// Must include <c>{label}</c>. Returns <see cref="DefaultPreviewFolderPattern"/> when blank.
        /// </summary>
        public string PreviewFolderPattern
        {
            get
            {
                return string.IsNullOrWhiteSpace(_previewFolderPattern) ? DefaultPreviewFolderPattern : _previewFolderPattern.Trim();
            }
        }

        /// <summary>
        /// Optional player file (or WebGL folder) name pattern without extension.
        /// Empty uses each platform's default (the build folder name on Android, the product name elsewhere).
        /// </summary>
        public string PlayerNamePattern
        {
            get
            {
                return string.IsNullOrWhiteSpace(_playerNamePattern) ? string.Empty : _playerNamePattern.Trim();
            }
        }

        /// <summary>
        /// Pre-release label of preview versions, e.g. <c>dev</c> in <c>1.6.1-dev+251025.1432</c>.
        /// Returns <c>dev</c> when blank.
        /// </summary>
        public string PreviewLabel
        {
            get
            {
                return string.IsNullOrWhiteSpace(_previewLabel) ? PreviewVersion.DefaultLabel : _previewLabel.Trim();
            }
        }

        /// <summary>
        /// Whether releases started from the editor ask for confirmation, showing the version change.
        /// Command line builds never ask.
        /// </summary>
        public bool IsReleaseConfirmationEnabled
        {
            get
            {
                return _isReleaseConfirmationEnabled;
            }
        }

        /// <summary>
        /// Whether the editor shows a build in Explorer or Finder after a build that is not launched.
        /// </summary>
        public bool IsBuildRevealEnabled
        {
            get
            {
                return _isBuildRevealEnabled;
            }
        }

        /// <summary>
        /// Package format of Android release builds.
        /// </summary>
        public AndroidReleaseFormat AndroidReleaseFormat
        {
            get
            {
                return _androidReleaseFormat;
            }
        }

        /// <summary>
        /// Native debug symbols level applied during Android release builds and restored afterwards.
        /// </summary>
        public AndroidDebugSymbols AndroidReleaseSymbols
        {
            get
            {
                return _androidReleaseSymbols;
            }
        }

        /// <summary>
        /// Compression format applied during WebGL release builds and restored afterwards.
        /// Previews leave the editor setting unchanged.
        /// </summary>
        public WebGLCompressionFormat WebGLReleaseCompression
        {
            get
            {
                return _webGLReleaseCompression;
            }
        }

        /// <summary>
        /// Whether Unity embeds a JavaScript decompression fallback during WebGL release builds.
        /// Disabled by default so Brotli or Gzip sites serve pre-compressed files directly.
        /// </summary>
        public bool IsWebGLDecompressionFallbackEnabled
        {
            get
            {
                return _isWebGLDecompressionFallbackEnabled;
            }
        }

        /// <summary>
        /// Whether WebGL release builds enable engine code stripping, High managed stripping,
        /// IL2CPP OptimizeSize + Master configuration, debug symbols off, and explicit-only exceptions,
        /// restoring the project settings afterwards.
        /// </summary>
        public bool IsWebGLReleaseSizeOptimizationEnabled
        {
            get
            {
                return _isWebGLReleaseSizeOptimizationEnabled;
            }
        }

        /// <summary>
        /// Whether <c>*_DoNotShip</c> directories inside the built WebGL output folder are deleted after release builds.
        /// </summary>
        public bool IsWebGLDoNotShipCleanupEnabled
        {
            get
            {
                return _isWebGLDoNotShipCleanupEnabled;
            }
        }

        /// <summary>
        /// Optional soft target in bytes for initial WebGL boot files (<c>Build/</c>, <c>index.html</c>, <c>TemplateData/</c>);
        /// <c>0</c> disables the check.
        /// </summary>
        public long WebGLInitialBootBudgetBytes
        {
            get
            {
                return _webGLInitialBootBudgetBytes > 0L ? _webGLInitialBootBudgetBytes : 0L;
            }
        }

        /// <summary>
        /// Optional soft target in bytes for the entire WebGL output folder including <c>StreamingAssets/</c>;
        /// <c>0</c> disables the check.
        /// </summary>
        public long WebGLTotalSizeBudgetBytes
        {
            get
            {
                return _webGLTotalSizeBudgetBytes > 0L ? _webGLTotalSizeBudgetBytes : 0L;
            }
        }

        /// <summary>
        /// Optional hard cap in bytes for the entire WebGL output folder; <c>0</c> disables the cap.
        /// Exceeding a positive cap fails the WebGL build with <c>BuildFailedException</c>.
        /// </summary>
        public long WebGLHardFailSizeBytes
        {
            get
            {
                return _webGLHardFailSizeBytes > 0L ? _webGLHardFailSizeBytes : 0L;
            }
        }

        /// <summary>
        /// Sets the compression format used for WebGL release builds.
        /// </summary>
        public void SetWebGLReleaseCompression(WebGLCompressionFormat compression, bool isSaved = true)
        {
            _webGLReleaseCompression = compression;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets whether WebGL release builds enable Unity's JavaScript decompression fallback.
        /// </summary>
        public void SetWebGLDecompressionFallbackEnabled(bool isEnabled, bool isSaved = true)
        {
            _isWebGLDecompressionFallbackEnabled = isEnabled;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets whether WebGL release builds apply stripping, IL2CPP OptimizeSize + Master, and symbol/exception size optimizations.
        /// </summary>
        public void SetWebGLReleaseSizeOptimizationEnabled(bool isEnabled, bool isSaved = true)
        {
            _isWebGLReleaseSizeOptimizationEnabled = isEnabled;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets whether WebGL release builds remove <c>*_DoNotShip</c> folders from the built site directory.
        /// </summary>
        public void SetWebGLDoNotShipCleanupEnabled(bool isEnabled, bool isSaved = true)
        {
            _isWebGLDoNotShipCleanupEnabled = isEnabled;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets the optional initial WebGL boot size budget in bytes (<c>0</c> disables the budget).
        /// </summary>
        public void SetWebGLInitialBootBudgetBytes(long budgetBytes, bool isSaved = true)
        {
            _webGLInitialBootBudgetBytes = budgetBytes > 0L ? budgetBytes : 0L;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets the optional total WebGL output size budget in bytes (<c>0</c> disables the budget).
        /// </summary>
        public void SetWebGLTotalSizeBudgetBytes(long budgetBytes, bool isSaved = true)
        {
            _webGLTotalSizeBudgetBytes = budgetBytes > 0L ? budgetBytes : 0L;
            if (isSaved)
            {
                Save(true);
            }
        }

        /// <summary>
        /// Sets the optional hard-fail WebGL total size limit in bytes (<c>0</c> disables hard failure).
        /// </summary>
        public void SetWebGLHardFailSizeBytes(long hardFailBytes, bool isSaved = true)
        {
            _webGLHardFailSizeBytes = hardFailBytes > 0L ? hardFailBytes : 0L;
            if (isSaved)
            {
                Save(true);
            }
        }

        internal void SetOutputFolder(string outputFolder)
        {
            _outputFolder = outputFolder;
            Save(true);
        }

        internal void SetReleaseFolderPattern(string pattern)
        {
            _releaseFolderPattern = pattern;
            Save(true);
        }

        internal void SetPreviewFolderPattern(string pattern)
        {
            _previewFolderPattern = pattern;
            Save(true);
        }

        internal void SetPlayerNamePattern(string pattern)
        {
            _playerNamePattern = pattern;
            Save(true);
        }

        internal void SetPreviewLabel(string previewLabel)
        {
            _previewLabel = previewLabel;
            Save(true);
        }

        internal void SetReleaseConfirmationEnabled(bool isEnabled)
        {
            _isReleaseConfirmationEnabled = isEnabled;
            Save(true);
        }

        internal void SetBuildRevealEnabled(bool isEnabled)
        {
            _isBuildRevealEnabled = isEnabled;
            Save(true);
        }

        internal void SetAndroidReleaseFormat(AndroidReleaseFormat format)
        {
            _androidReleaseFormat = format;
            Save(true);
        }

        internal void SetAndroidReleaseSymbols(AndroidDebugSymbols symbols)
        {
            _androidReleaseSymbols = symbols;
            Save(true);
        }
    }
}
