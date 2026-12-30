using LargeFileSort.Entities;
using LargeFileSort.Mergers;
using LargeFileSort.Preparators;
using LargeFileSort.Sorts;

namespace LargeFileSort;

internal static class Program
{
    private const long DefaultChunkSizeBytes = 1_000_000_000; // 1 GB

    private static void Main(string[] args)
    {
        var path = Console.ReadLine();
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var result = BuildSorter<KeyValueFileLine>(KeyValueFileLine.AverageSizeBytes).SortAndSave(path);

        Console.WriteLine(result);
    }

    private static ExternalMergeFileSort<T> BuildSorter<T>(int averageLineSizeBytes)
        where T : IFileLine<T>
    {
        var merger = new HeapMerger<T>();
        var preparator = new FixedSizeChunkPreparator<T>(averageLineSizeBytes, DefaultChunkSizeBytes);

        return new ExternalMergeFileSort<T>(merger, preparator);
    }
}
