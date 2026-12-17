using System;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// Serializable on-disk byte breakdown of a directory build (such as a WebGL site),
    /// separating initial boot files from <c>StreamingAssets/</c> payloads and evaluating optional byte budgets.
    /// </summary>
    [Serializable]
    public sealed class BuildSizeReportData
    {
        /// <summary>
        /// Sum of on-disk bytes for initial boot files (<c>Build/</c>, <c>index.html</c>, <c>TemplateData/</c>, and other non-streaming site files).
        /// </summary>
        public long InitialBootBytes;

        /// <summary>
        /// Sum of on-disk bytes under <c>StreamingAssets/</c>.
        /// </summary>
        public long StreamingAssetsBytes;

        /// <summary>
        /// Total recursive on-disk bytes in the build directory (excluding <c>build-info.json</c> and <c>build-size-report.json</c>).
        /// </summary>
        public long TotalSizeBytes;

        /// <summary>
        /// Number of non-manifest asset or bundle files under <c>StreamingAssets/</c>.
        /// </summary>
        public int StreamingPackCount;

        /// <summary>
        /// Configured initial boot target in bytes (<c>0</c> when disabled).
        /// </summary>
        public long InitialBootBudgetBytes;

        /// <summary>
        /// Configured total build target in bytes (<c>0</c> when disabled).
        /// </summary>
        public long TotalSizeBudgetBytes;

        /// <summary>
        /// Configured hard-fail total build size limit in bytes (<c>0</c> when disabled).
        /// </summary>
        public long HardFailSizeBytes;

        /// <summary>
        /// True when <see cref="InitialBootBudgetBytes"/> is <c>0</c> or <see cref="InitialBootBytes"/> does not exceed it.
        /// </summary>
        public bool IsWithinInitialBootBudget = true;

        /// <summary>
        /// True when <see cref="TotalSizeBudgetBytes"/> is <c>0</c> or <see cref="TotalSizeBytes"/> does not exceed it.
        /// </summary>
        public bool IsWithinTotalSizeBudget = true;

        /// <summary>
        /// True when <see cref="HardFailSizeBytes"/> is <c>0</c> or <see cref="TotalSizeBytes"/> does not exceed it.
        /// </summary>
        public bool IsWithinHardFailLimit = true;

        /// <summary>
        /// Deterministically sorted per-file entries relative to the build directory.
        /// </summary>
        public BuildSizeFileEntry[] Files = Array.Empty<BuildSizeFileEntry>();
    }
}
