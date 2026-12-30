using System.Text;
using TestFileGeneratorTool.Extensions;

namespace TestFileGeneratorTool;

public static class TestFileGenerator
{
    private const int MinStringLength = 15;
    private const int MaxStringLength = 2_048;
    private const int DuplicatePoolSize = 100;
    private const double DuplicateProbability = 0.25;
    private const int BufferSizeBytes = 64 * 1024;
    private const long BytesInMegabyte = 1_000_000;
    private const string AllowedChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static void GenerateRandom(string filePath, int maxSizeMb, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSizeMb);

        GenerateRandomBytes(filePath, maxSizeMb * BytesInMegabyte, seed);
    }

    public static void GenerateRandomBytes(
        string filePath,
        long maxSizeBytes,
        int? seed = null,
        int maxStringLength = MaxStringLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSizeBytes);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStringLength, MinStringLength);

        var random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        var duplicatePool = new List<string>(DuplicatePoolSize);
        var newLineByteCount = Utf8NoBom.GetByteCount(Environment.NewLine);

        using var writer = OpenWriter(filePath);

        var totalBytes = 0L;
        while (totalBytes < maxSizeBytes)
        {
            string value;
            if (duplicatePool.Count > 0 && random.NextDouble() < DuplicateProbability)
            {
                value = duplicatePool[random.Next(duplicatePool.Count)];
            }
            else
            {
                value = random.NextString(AllowedChars, MinStringLength, maxStringLength);
                if (duplicatePool.Count < DuplicatePoolSize)
                {
                    duplicatePool.Add(value);
                }
            }

            var line = $"{random.Next()}. {value}";
            var lineBytes = Utf8NoBom.GetByteCount(line) + newLineByteCount;

            if (totalBytes > 0 && totalBytes + lineBytes > maxSizeBytes)
            {
                break;
            }

            writer.WriteLine(line);
            totalBytes += lineBytes;
        }
    }

    public static void GenerateFromLine(string filePath, long sizeBytes, string line)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeBytes);
        ArgumentException.ThrowIfNullOrEmpty(line);

        using var writer = OpenWriter(filePath);

        var lineBytes = Utf8NoBom.GetByteCount(line) + Utf8NoBom.GetByteCount(Environment.NewLine);
        var remaining = sizeBytes;
        while (remaining > 0)
        {
            writer.WriteLine(line);
            remaining -= lineBytes;
        }
    }

    public static void GenerateFromList(string filePath, IEnumerable<string> lines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(lines);

        using var writer = OpenWriter(filePath);

        foreach (var line in lines)
        {
            writer.WriteLine(line);
        }
    }

    private static StreamWriter OpenWriter(string filePath)
    {
        var stream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            BufferSizeBytes,
            FileOptions.SequentialScan);

        return new StreamWriter(stream, Utf8NoBom, BufferSizeBytes);
    }
}
