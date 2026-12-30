using System.Diagnostics;
using System.Globalization;
using LargeFileSort.Entities;
using LargeFileSort.Mergers;
using LargeFileSort.Mergers.Abstract;
using LargeFileSort.Preparators;
using LargeFileSort.Sorts;

namespace LargeFileSort;

internal static class Program
{
    private const long BytesInMegabyte = 1_000_000;
    private const long DefaultChunkSizeMb = 500;

    private static int Main(string[] args)
    {
        if (args.Any(arg => arg is "-h" or "--help"))
        {
            PrintUsage();
            return 0;
        }

        string? inputPath = null;
        var mergerName = "heap";
        var chunkSizeMb = DefaultChunkSizeMb;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--merger" when i + 1 < args.Length:
                    mergerName = args[++i];
                    break;
                case "--chunk-mb" when i + 1 < args.Length:
                    if (!long.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out chunkSizeMb) || chunkSizeMb <= 0)
                    {
                        Console.Error.WriteLine("Error: --chunk-mb must be a positive integer.");
                        return 1;
                    }

                    break;
                default:
                    if (args[i].StartsWith('-'))
                    {
                        Console.Error.WriteLine($"Error: Unknown or incomplete option '{args[i]}'.");
                        PrintUsage();
                        return 1;
                    }

                    inputPath ??= args[i];
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(inputPath))
        {
            Console.Write("Enter input file path: ");
            inputPath = Console.ReadLine();
        }

        if (string.IsNullOrWhiteSpace(inputPath))
        {
            Console.Error.WriteLine("Error: Input file path is required.");
            PrintUsage();
            return 1;
        }

        try
        {
            var sorter = BuildSorter<KeyValueFileLine>(
                mergerName,
                KeyValueFileLine.AverageSizeBytes,
                chunkSizeMb * BytesInMegabyte);

            var stopwatch = Stopwatch.StartNew();
            var outputPath = sorter.SortAndSave(inputPath);
            stopwatch.Stop();

            Console.WriteLine($"Sorted file saved to: {outputPath} ({stopwatch.Elapsed.TotalSeconds:F2}s)");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException or FormatException or IOException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static ExternalMergeFileSort<T> BuildSorter<T>(string mergerName, int averageLineSizeBytes, long chunkSizeBytes)
        where T : IFileLine<T>
    {
        IMerger<T> merger = mergerName.ToLowerInvariant() switch
        {
            "heap" => new HeapMerger<T>(),
            "twoway" => new TwoWayRecursiveMerger<T>(),
            _ => throw new ArgumentException($"Unsupported merger '{mergerName}'. Expected 'heap' or 'twoway'.")
        };

        var preparator = new FixedSizeChunkPreparator<T>(averageLineSizeBytes, chunkSizeBytes);
        return new ExternalMergeFileSort<T>(merger, preparator);
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: LargeFileSort <input-path> [--merger heap|twoway] [--chunk-mb <size>]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --merger <heap|twoway>  Merge strategy to use (default: heap)");
        Console.WriteLine($"  --chunk-mb <size>       Maximum in-memory chunk size in MB (default: {DefaultChunkSizeMb})");
        Console.WriteLine("  -h, --help              Show this help message");
    }
}
