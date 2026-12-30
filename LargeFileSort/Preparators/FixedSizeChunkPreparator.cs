using LargeFileSort.Entities;
using LargeFileSort.Preparators.Abstract;

namespace LargeFileSort.Preparators;

public sealed class FixedSizeChunkPreparator<T> : IPreparator<T>
    where T : IFileLine<T>
{
    // Limits chunk buffer to a fraction of available memory to leave room for sorting overhead and GC.
    private const double MaxMemoryUsageAllowed = 0.2;

    private readonly long _maxChunkSizeBytes;
    private readonly int _averageLineSizeBytes;

    public FixedSizeChunkPreparator(int averageLineSizeBytes, long? chunkSizeBytes = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(averageLineSizeBytes);

        if (chunkSizeBytes.HasValue)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSizeBytes.Value);
        }

        var memoryInfo = GC.GetGCMemoryInfo();
        var memoryLimitBytes = Math.Max(1L, (long)(memoryInfo.TotalAvailableMemoryBytes * MaxMemoryUsageAllowed));

        _averageLineSizeBytes = averageLineSizeBytes;
        _maxChunkSizeBytes = chunkSizeBytes.HasValue
            ? Math.Min(memoryLimitBytes, chunkSizeBytes.Value)
            : memoryLimitBytes;
    }

    public IReadOnlyList<string> PrepareChunks(string path, string tempFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(tempFolder);

        Directory.CreateDirectory(tempFolder);

        var fileSizeBytes = new FileInfo(path).Length;
        if (fileSizeBytes == 0)
        {
            return [];
        }

        var estimatedItems = Math.Min(_maxChunkSizeBytes, fileSizeBytes) / _averageLineSizeBytes;
        var initialCapacity = (int)Math.Clamp(estimatedItems, 16, Array.MaxLength);

        var items = new List<T>(initialCapacity);
        var chunks = new List<string>();
        var newLineByteCount = FileIoDefaults.Utf8NoBom.GetByteCount(Environment.NewLine);

        using var reader = FileIoDefaults.OpenReader(path);

        var windowBytes = 0L;
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0)
            {
                continue;
            }

            items.Add(T.Parse(line));
            windowBytes += FileIoDefaults.Utf8NoBom.GetByteCount(line) + newLineByteCount;

            if (windowBytes >= _maxChunkSizeBytes)
            {
                chunks.Add(SortAndSaveChunk(tempFolder, items));
                items.Clear();
                windowBytes = 0;
            }
        }

        if (items.Count > 0)
        {
            chunks.Add(SortAndSaveChunk(tempFolder, items));
            items.Clear();
        }

        return chunks;
    }

    private static string SortAndSaveChunk(string tempFolder, List<T> items)
    {
        // List<T>.Sort uses IntroSort (QuickSort + HeapSort + InsertionSort).
        items.Sort();

        var chunkPath = Path.Combine(tempFolder, $"chunk_{Guid.NewGuid():N}.txt");
        using var writer = FileIoDefaults.OpenWriter(chunkPath);

        foreach (var item in items)
        {
            writer.WriteLine(item.OriginalLine);
        }

        return chunkPath;
    }
}
