using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// Reads and writes <c>build-size-report.json</c> next to <c>build-info.json</c> or at an explicit path.
    /// </summary>
    public static class BuildSizeReportFile
    {
        public const string FileName = "build-size-report.json";

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>
        /// Default report path for a player location: next to <c>build-info.json</c> in the parent folder of the player or WebGL site folder.
        /// </summary>
        public static string GetPath(string playerLocation)
        {
            if (string.IsNullOrWhiteSpace(playerLocation))
            {
                throw new ArgumentException("Player location must not be empty.", nameof(playerLocation));
            }

            string normalized = Path.GetFullPath(playerLocation).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string folder = Path.GetDirectoryName(normalized);
            return Path.Combine(folder ?? string.Empty, FileName);
        }

        /// <summary>
        /// Serializes <paramref name="report"/> to <paramref name="reportFilePath"/> as UTF-8 JSON with LF line endings and returns the full written path.
        /// </summary>
        public static string WriteReport(string reportFilePath, BuildSizeReportData report)
        {
            if (string.IsNullOrWhiteSpace(reportFilePath))
            {
                throw new ArgumentException("Report file path must not be empty.", nameof(reportFilePath));
            }

            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            string fullPath = Path.GetFullPath(reportFilePath);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(report, true).Replace("\r\n", "\n").TrimEnd('\n') + "\n";
            File.WriteAllText(fullPath, json, Utf8NoBom);
            return fullPath;
        }

        /// <summary>
        /// Reads and deserializes a <see cref="BuildSizeReportData"/> JSON file from <paramref name="reportFilePath"/>.
        /// </summary>
        public static BuildSizeReportData ReadReport(string reportFilePath)
        {
            if (string.IsNullOrWhiteSpace(reportFilePath))
            {
                throw new ArgumentException("Report file path must not be empty.", nameof(reportFilePath));
            }

            string json = File.ReadAllText(Path.GetFullPath(reportFilePath), Encoding.UTF8);
            BuildSizeReportData report = JsonUtility.FromJson<BuildSizeReportData>(json) ?? new BuildSizeReportData();
            if (report.Files == null)
            {
                report.Files = Array.Empty<BuildSizeFileEntry>();
            }

            return report;
        }

        internal static string TryWriteForPlayer(BuildSizeReportData report, string playerLocation)
        {
            string filePath = GetPath(playerLocation);
            try
            {
                return WriteReport(filePath, report);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                BuildLog.Warning($"Could not write '{filePath}': {exception.Message}");
                return null;
            }
        }
    }
}
