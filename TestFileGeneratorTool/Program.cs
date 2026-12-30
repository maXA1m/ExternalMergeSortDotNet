using System.Diagnostics;
using System.Globalization;

namespace TestFileGeneratorTool;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Any(arg => arg is "-h" or "--help"))
        {
            PrintUsage();
            return 0;
        }

        string? filePath = null;
        string? sizeInput = null;
        int? seed = null;

        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--seed" && i + 1 < args.Length)
            {
                if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeed))
                {
                    Console.Error.WriteLine("Error: --seed must be a valid integer.");
                    return 1;
                }

                seed = parsedSeed;
            }
            else if (args[i].StartsWith('-'))
            {
                Console.Error.WriteLine($"Error: Unknown or incomplete option '{args[i]}'.");
                PrintUsage();
                return 1;
            }
            else if (filePath is null)
            {
                filePath = args[i];
            }
            else if (sizeInput is null)
            {
                sizeInput = args[i];
            }
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            Console.Write("Enter output file path: ");
            filePath = Console.ReadLine();
        }

        if (string.IsNullOrWhiteSpace(sizeInput))
        {
            Console.Write("Enter target file size in MB: ");
            sizeInput = Console.ReadLine();
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            Console.Error.WriteLine("Error: Output file path is required.");
            PrintUsage();
            return 1;
        }

        if (!int.TryParse(sizeInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxSizeMb) || maxSizeMb <= 0)
        {
            Console.Error.WriteLine("Error: Size in MB must be a positive integer.");
            PrintUsage();
            return 1;
        }

        try
        {
            var stopwatch = Stopwatch.StartNew();
            TestFileGenerator.GenerateRandom(filePath, maxSizeMb, seed);
            stopwatch.Stop();

            Console.WriteLine($"File has been created: {filePath} ({stopwatch.Elapsed.TotalSeconds:F2}s)");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: TestFileGeneratorTool <output-path> <size-mb> [--seed <int>]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --seed <int>  Optional random seed for reproducible output");
        Console.WriteLine("  -h, --help    Show this help message");
    }
}
