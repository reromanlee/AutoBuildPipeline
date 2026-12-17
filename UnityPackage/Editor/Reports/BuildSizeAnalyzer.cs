using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor.Build;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// Measures actual recursive on-disk build output sizes, classifies initial boot vs <c>StreamingAssets/</c> bytes,
    /// cleans <c>*_DoNotShip</c> directories, and enforces optional byte budgets.
    /// </summary>
    public static class BuildSizeAnalyzer
    {
        private const string DoNotShipSuffix = "_DoNotShip";
        private const string StreamingAssetsSegment = "StreamingAssets";
        private const double BytesPerMebibyte = 1048576.0;

        /// <summary>
        /// Recursively measures on-disk files inside <paramref name="directoryPath"/> (excluding <c>build-info.json</c>
        /// and <c>build-size-report.json</c>) and evaluates optional initial-boot, total, and hard-fail byte limits.
        /// </summary>
        public static BuildSizeReportData AnalyzeDirectory(
            string directoryPath,
            long initialBootTargetBytes = 0,
            long totalTargetBytes = 0,
            long hardFailTotalBytes = 0)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                throw new ArgumentException("Directory path must not be empty.", nameof(directoryPath));
            }

            string fullRoot = Path.GetFullPath(directoryPath);
            if (!Directory.Exists(fullRoot))
            {
                throw new DirectoryNotFoundException($"Build output directory '{fullRoot}' does not exist.");
            }

            string[] allFiles = Directory.GetFiles(fullRoot, "*", SearchOption.AllDirectories);
            List<BuildSizeFileEntry> entries = new List<BuildSizeFileEntry>(allFiles.Length);
            long initialBootBytes = 0L;
            long streamingAssetsBytes = 0L;
            long totalSizeBytes = 0L;
            int streamingPackCount = 0;

            for (int index = 0; index < allFiles.Length; index++)
            {
                string filePath = allFiles[index];
                string fileName = Path.GetFileName(filePath);
                if (IsExcludedReportFile(fileName))
                {
                    continue;
                }

                long sizeInBytes = new FileInfo(filePath).Length;
                string relativePath = ProjectPaths.ToRelative(fullRoot, filePath, ProjectPaths.IsCaseInsensitive);
                entries.Add(new BuildSizeFileEntry(relativePath, sizeInBytes));
                totalSizeBytes += sizeInBytes;

                if (IsInsideDoNotShipDirectory(relativePath))
                {
                    continue;
                }

                if (IsStreamingAssetsPath(relativePath))
                {
                    streamingAssetsBytes += sizeInBytes;
                    if (!IsStreamingMetadataFile(fileName))
                    {
                        streamingPackCount++;
                    }
                }
                else
                {
                    initialBootBytes += sizeInBytes;
                }
            }

            entries.Sort(CompareEntries);

            long normalizedInitialBudget = initialBootTargetBytes > 0L ? initialBootTargetBytes : 0L;
            long normalizedTotalBudget = totalTargetBytes > 0L ? totalTargetBytes : 0L;
            long normalizedHardFail = hardFailTotalBytes > 0L ? hardFailTotalBytes : 0L;

            return new BuildSizeReportData
            {
                InitialBootBytes = initialBootBytes,
                StreamingAssetsBytes = streamingAssetsBytes,
                TotalSizeBytes = totalSizeBytes,
                StreamingPackCount = streamingPackCount,
                InitialBootBudgetBytes = normalizedInitialBudget,
                TotalSizeBudgetBytes = normalizedTotalBudget,
                HardFailSizeBytes = normalizedHardFail,
                IsWithinInitialBootBudget = normalizedInitialBudget == 0L || initialBootBytes <= normalizedInitialBudget,
                IsWithinTotalSizeBudget = normalizedTotalBudget == 0L || totalSizeBytes <= normalizedTotalBudget,
                IsWithinHardFailLimit = normalizedHardFail == 0L || totalSizeBytes <= normalizedHardFail,
                Files = entries.ToArray()
            };
        }

        /// <summary>
        /// Deletes every <c>*_DoNotShip</c> directory inside <paramref name="directoryPath"/> and returns how many were removed.
        /// </summary>
        public static int RemoveDoNotShipDirectories(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            {
                return 0;
            }

            string[] directories = Directory.GetDirectories(directoryPath, "*" + DoNotShipSuffix, SearchOption.AllDirectories);
            if (directories.Length == 0)
            {
                return 0;
            }

            Array.Sort(directories, CompareByDescendingLength);
            int removedCount = 0;
            for (int index = 0; index < directories.Length; index++)
            {
                string candidate = directories[index];
                if (Directory.Exists(candidate))
                {
                    Directory.Delete(candidate, recursive: true);
                    removedCount++;
                }
            }

            return removedCount;
        }

        /// <summary>
        /// Throws <see cref="BuildFailedException"/> when <paramref name="report"/> exceeds a positive <see cref="BuildSizeReportData.HardFailSizeBytes"/>.
        /// </summary>
        public static void EnsureWithinHardFailLimit(BuildSizeReportData report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (report.HardFailSizeBytes > 0L && report.TotalSizeBytes > report.HardFailSizeBytes)
            {
                throw new BuildFailedException(FormatHardFailMessage(report));
            }
        }

        internal static string FormatHardFailMessage(BuildSizeReportData report)
        {
            double actualMib = report.TotalSizeBytes / BytesPerMebibyte;
            double limitMib = report.HardFailSizeBytes / BytesPerMebibyte;
            return string.Format(
                CultureInfo.InvariantCulture,
                "WebGL build size {0} B ({1:F2} MiB) exceeded hard fail limit {2} B ({3:F2} MiB).",
                report.TotalSizeBytes,
                actualMib,
                report.HardFailSizeBytes,
                limitMib);
        }

        private static bool IsExcludedReportFile(string fileName)
        {
            return string.Equals(fileName, BuildInfoFile.FileName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, BuildSizeReportFile.FileName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInsideDoNotShipDirectory(string relativePath)
        {
            int segmentStart = 0;
            int slashIndex = relativePath.IndexOf('/');
            while (slashIndex >= 0)
            {
                int segmentLength = slashIndex - segmentStart;
                if (segmentLength >= DoNotShipSuffix.Length &&
                    string.Compare(
                        relativePath,
                        slashIndex - DoNotShipSuffix.Length,
                        DoNotShipSuffix,
                        0,
                        DoNotShipSuffix.Length,
                        StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return true;
                }

                segmentStart = slashIndex + 1;
                slashIndex = relativePath.IndexOf('/', segmentStart);
            }

            return false;
        }

        private static bool IsStreamingAssetsPath(string relativePath)
        {
            if (relativePath.StartsWith(StreamingAssetsSegment + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return relativePath.IndexOf("/" + StreamingAssetsSegment + "/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsStreamingMetadataFile(string fileName)
        {
            return fileName.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) ||
                   fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "manifest.json", StringComparison.OrdinalIgnoreCase) ||
                   fileName.EndsWith("-manifest.json", StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareEntries(BuildSizeFileEntry left, BuildSizeFileEntry right)
        {
            int ignoreCaseOrder = StringComparer.OrdinalIgnoreCase.Compare(left.Path, right.Path);
            if (ignoreCaseOrder != 0)
            {
                return ignoreCaseOrder;
            }

            return StringComparer.Ordinal.Compare(left.Path, right.Path);
        }

        private static int CompareByDescendingLength(string left, string right)
        {
            return right.Length.CompareTo(left.Length);
        }
    }
}
