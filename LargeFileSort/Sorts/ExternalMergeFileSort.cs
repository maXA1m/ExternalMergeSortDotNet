using LargeFileSort.Entities;
using LargeFileSort.Mergers.Abstract;
using LargeFileSort.Preparators.Abstract;
using LargeFileSort.Sorts.Abstract;

namespace LargeFileSort.Sorts;

public sealed class ExternalMergeFileSort<T>(IMerger<T> merger, IPreparator<T> preparator) : IFileSort<T>
    where T : IFileLine<T>
{
    private readonly IMerger<T> _merger = merger ?? throw new ArgumentNullException(nameof(merger));
    private readonly IPreparator<T> _preparator = preparator ?? throw new ArgumentNullException(nameof(preparator));

    public string SortAndSave(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Input file not found.", fullPath);
        }

        var folder = Path.GetDirectoryName(fullPath) ?? Directory.GetCurrentDirectory();
        var tempFolder = Path.Combine(folder, $".sort_temp_{Guid.NewGuid():N}");
        var sortedFilePath = Path.Combine(
            folder,
            $"{Path.GetFileNameWithoutExtension(fullPath)}_sorted{Path.GetExtension(fullPath)}");

        Directory.CreateDirectory(tempFolder);
        try
        {
            var chunks = _preparator.PrepareChunks(fullPath, tempFolder);
            if (chunks.Count == 0)
            {
                using var _ = File.Create(sortedFilePath);
                return sortedFilePath;
            }

            var finalChunk = chunks.Count == 1
                ? chunks[0]
                : _merger.MergeChunks(chunks, tempFolder);

            File.Move(finalChunk, sortedFilePath, overwrite: true);
            return sortedFilePath;
        }
        finally
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, recursive: true);
            }
        }
    }
}
