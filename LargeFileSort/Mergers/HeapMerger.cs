using LargeFileSort.Entities;
using LargeFileSort.Mergers.Abstract;

namespace LargeFileSort.Mergers;

public sealed class HeapMerger<T> : IMerger<T>
    where T : IFileLine<T>
{
    public const int DefaultMaxMergeWays = 128;

    private readonly int _maxMergeWays;

    public HeapMerger(int maxMergeWays = DefaultMaxMergeWays)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxMergeWays, 2);
        _maxMergeWays = maxMergeWays;
    }

    public string MergeChunks(IReadOnlyList<string> chunks, string tempFolder)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentException.ThrowIfNullOrWhiteSpace(tempFolder);

        if (chunks.Count == 0)
        {
            throw new ArgumentException("At least one chunk is required.", nameof(chunks));
        }

        IReadOnlyList<string> currentPass = chunks;
        while (currentPass.Count > 1)
        {
            var nextPass = new List<string>((currentPass.Count + _maxMergeWays - 1) / _maxMergeWays);

            for (var offset = 0; offset < currentPass.Count; offset += _maxMergeWays)
            {
                var batchSize = Math.Min(_maxMergeWays, currentPass.Count - offset);
                if (batchSize == 1)
                {
                    nextPass.Add(currentPass[offset]);
                    continue;
                }

                var batch = new List<string>(batchSize);
                for (var i = 0; i < batchSize; i++)
                {
                    batch.Add(currentPass[offset + i]);
                }

                nextPass.Add(MergeBatch(batch, tempFolder));
            }

            currentPass = nextPass;
        }

        return currentPass[0];
    }

    private static string MergeBatch(List<string> batch, string tempFolder)
    {
        var readers = new List<(string ChunkPath, StreamReader Reader)>(batch.Count);
        try
        {
            var queue = new PriorityQueue<(string ChunkPath, StreamReader Reader), T>(batch.Count);
            foreach (var chunkPath in batch)
            {
                var reader = FileIoDefaults.OpenReader(chunkPath);
                var entry = (chunkPath, reader);
                readers.Add(entry);

                var line = ReadNextNonEmptyLine(reader);
                if (line is not null)
                {
                    queue.Enqueue(entry, T.Parse(line));
                }
            }

            var mergedChunkPath = Path.Combine(tempFolder, $"chunk_{Guid.NewGuid():N}.txt");
            using var writer = FileIoDefaults.OpenWriter(mergedChunkPath);

            while (queue.TryDequeue(out var entry, out var fileLine))
            {
                writer.WriteLine(fileLine.OriginalLine);

                var nextLine = ReadNextNonEmptyLine(entry.Reader);
                if (nextLine is not null)
                {
                    queue.Enqueue(entry, T.Parse(nextLine));
                }
                else
                {
                    CloseAndDeleteQuietly(entry.ChunkPath, entry.Reader);
                }
            }

            return mergedChunkPath;
        }
        finally
        {
            foreach (var (chunkPath, reader) in readers)
            {
                CloseAndDeleteQuietly(chunkPath, reader);
            }
        }
    }

    private static string? ReadNextNonEmptyLine(StreamReader reader)
    {
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0)
            {
                return line;
            }
        }

        return null;
    }

    private static void CloseAndDeleteQuietly(string chunkPath, StreamReader reader)
    {
        reader.Dispose();

        try
        {
            if (File.Exists(chunkPath))
            {
                File.Delete(chunkPath);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup; the temporary directory is deleted after sorting completes.
        }
    }
}
