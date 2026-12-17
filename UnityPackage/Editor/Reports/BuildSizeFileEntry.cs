using System;

namespace reromanlee.AutoBuildPipeline.Editor
{
    /// <summary>
    /// Single file entry inside <see cref="BuildSizeReportData"/> with a forward-slash path relative to the output folder.
    /// </summary>
    [Serializable]
    public struct BuildSizeFileEntry
    {
        /// <summary>
        /// Forward-slash relative path inside the analyzed build directory, e.g. <c>Build/App.wasm.br</c>.
        /// </summary>
        public string Path;

        /// <summary>
        /// Exact on-disk file size in bytes.
        /// </summary>
        public long SizeInBytes;

        public BuildSizeFileEntry(string path, long sizeInBytes)
        {
            Path = path ?? string.Empty;
            SizeInBytes = sizeInBytes >= 0L ? sizeInBytes : 0L;
        }
    }
}
