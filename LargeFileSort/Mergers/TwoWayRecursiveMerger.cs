using LargeFileSort.Entities;
using LargeFileSort.Mergers.Abstract;

namespace LargeFileSort.Mergers;

public sealed class TwoWayRecursiveMerger<T> : IMerger<T>
    where T : IFileLine<T>
{
    public string MergeChunks(IReadOnlyList<string> chunks, string tempFolder)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentException.ThrowIfNullOrWhiteSpace(tempFolder);

        if (chunks.Count == 0)
        {
            throw new ArgumentException("At least one chunk is required.", nameof(chunks));
        }

        return Merge(chunks, tempFolder, 0, chunks.Count - 1);
    }

    private static string Merge(IReadOnlyList<string> chunks, string tempFolder, int left, int right)
    {
        if (left >= right)
        {
            return chunks[left];
        }

        var mid = left + (right - left) / 2;
        var leftChunk = Merge(chunks, tempFolder, left, mid);
        var rightChunk = Merge(chunks, tempFolder, mid + 1, right);

        var mergedChunkPath = Path.Combine(tempFolder, $"chunk_{Guid.NewGuid():N}.txt");

        using (var writer = FileIoDefaults.OpenWriter(mergedChunkPath))
        using (var leftReader = FileIoDefaults.OpenReader(leftChunk))
        using (var rightReader = FileIoDefaults.OpenReader(rightChunk))
        {
            var leftLine = ReadNextNonEmptyLine(leftReader);
            var rightLine = ReadNextNonEmptyLine(rightReader);

            if (leftLine is not null && rightLine is not null)
            {
                var leftItem = T.Parse(leftLine);
                var rightItem = T.Parse(rightLine);

                while (true)
                {
                    if (leftItem.CompareTo(rightItem) <= 0)
                    {
                        writer.WriteLine(leftLine);
                        leftLine = ReadNextNonEmptyLine(leftReader);
                        if (leftLine is null)
                        {
                            break;
                        }

                        leftItem = T.Parse(leftLine);
                    }
                    else
                    {
                        writer.WriteLine(rightLine);
                        rightLine = ReadNextNonEmptyLine(rightReader);
                        if (rightLine is null)
                        {
                            break;
                        }

                        rightItem = T.Parse(rightLine);
                    }
                }
            }

            while (leftLine is not null)
            {
                writer.WriteLine(leftLine);
                leftLine = ReadNextNonEmptyLine(leftReader);
            }

            while (rightLine is not null)
            {
                writer.WriteLine(rightLine);
                rightLine = ReadNextNonEmptyLine(rightReader);
            }
        }

        File.Delete(leftChunk);
        File.Delete(rightChunk);

        return mergedChunkPath;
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
}
