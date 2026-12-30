using LargeFileSort.Entities;
using LargeFileSort.Mergers;
using LargeFileSort.Mergers.Abstract;
using LargeFileSort.Preparators;
using LargeFileSort.Sorts;
using TestFileGeneratorTool;

namespace Tests;

public enum MergerKind
{
    Heap,
    TwoWay
}

[TestFixture(MergerKind.Heap)]
[TestFixture(MergerKind.TwoWay)]
public sealed class ExternalMergeFileSortTests(MergerKind mergerKind)
{
    private string _workDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _workDir = Path.Combine(Path.GetTempPath(), $"ExternalMergeSortTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_workDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_workDir))
        {
            Directory.Delete(_workDir, recursive: true);
        }
    }

    [Test]
    public void SortAndSave_SimpleExampleFromTask_ProducesExpectedOrder()
    {
        var inputLines = new[]
        {
            "415. Apple",
            "30432. Something something something",
            "1. Apple",
            "32. Cherry is the best",
            "2. Banana is yellow"
        };

        var expectedLines = new[]
        {
            "1. Apple",
            "415. Apple",
            "2. Banana is yellow",
            "32. Cherry is the best",
            "30432. Something something something"
        };

        var inputPath = CreateInputFile("simple.txt", inputLines);
        var sorter = CreateSorter();

        var resultPath = sorter.SortAndSave(inputPath);

        Assert.That(File.ReadAllLines(resultPath), Is.EqualTo(expectedLines));
    }

    [Test]
    public void SortAndSave_WithDuplicates_SortsByStringThenNumber()
    {
        var inputLines = new[]
        {
            "415. Apple",
            "416. Apple",
            "414. Apple",
            "415. Apple",
            "30432. Something something something",
            "1. Apple",
            "32. Cherry is the best",
            "2. Banana is yellow",
            "0. Banana is yellow",
            "1. Banana is yellow"
        };

        var expectedLines = new[]
        {
            "1. Apple",
            "414. Apple",
            "415. Apple",
            "415. Apple",
            "416. Apple",
            "0. Banana is yellow",
            "1. Banana is yellow",
            "2. Banana is yellow",
            "32. Cherry is the best",
            "30432. Something something something"
        };

        var inputPath = CreateInputFile("duplicates.txt", inputLines);
        var sorter = CreateSorter(chunkSizeBytes: 80); // Force multiple chunks

        var resultPath = sorter.SortAndSave(inputPath);

        Assert.That(File.ReadAllLines(resultPath), Is.EqualTo(expectedLines));
    }

    [Test]
    public void SortAndSave_EmptyFile_CreatesEmptySortedFileAndCleansUpTempDir()
    {
        var inputPath = Path.Combine(_workDir, "empty.txt");
        File.WriteAllText(inputPath, string.Empty);

        var resultPath = CreateSorter().SortAndSave(inputPath);

        Assert.That(resultPath, Is.Not.EqualTo(inputPath));
        Assert.That(File.Exists(resultPath), Is.True);
        Assert.That(new FileInfo(resultPath).Length, Is.EqualTo(0));
        Assert.That(Directory.GetDirectories(_workDir), Is.Empty);
    }

    [Test]
    public void SortAndSave_SingleLine_ProducesMatchingOutputAndCleansUpTempDir()
    {
        var inputPath = CreateInputFile("single.txt", ["7. Only line"]);

        var resultPath = CreateSorter().SortAndSave(inputPath);

        Assert.That(File.ReadAllLines(resultPath), Is.EqualTo(new[] { "7. Only line" }));
        Assert.That(Directory.GetDirectories(_workDir), Is.Empty);
    }

    [Test]
    public void SortAndSave_ReverseSortedAcrossMultipleChunks_ProducesSortedOutput()
    {
        var inputLines = Enumerable.Range(1, 200)
            .Reverse()
            .Select(i => $"{i}. Item_{i:D3}")
            .ToArray();

        var expectedLines = Enumerable.Range(1, 200)
            .Select(i => $"{i}. Item_{i:D3}")
            .ToArray();

        var inputPath = CreateInputFile("reverse.txt", inputLines);
        var sorter = CreateSorter(chunkSizeBytes: 512);

        var resultPath = sorter.SortAndSave(inputPath);

        Assert.That(File.ReadAllLines(resultPath), Is.EqualTo(expectedLines));
        Assert.That(Directory.GetDirectories(_workDir), Is.Empty);
    }

    [Test]
    public void SortAndSave_FileContainingBlankLines_IgnoresBlankLinesAndSortsAllData()
    {
        var inputLines = new[]
        {
            "20. Cherry",
            string.Empty,
            "10. Apple",
            string.Empty,
            "5. Apple"
        };

        var inputPath = CreateInputFile("blanks.txt", inputLines);

        var resultPath = CreateSorter().SortAndSave(inputPath);

        Assert.That(File.ReadAllLines(resultPath), Is.EqualTo(new[] { "5. Apple", "10. Apple", "20. Cherry" }));
    }

    [Test]
    public void SortAndSave_WhenOutputAlreadyExists_OverwritesOutputFile()
    {
        var inputPath = CreateInputFile("repeat.txt", ["2. B", "1. A"]);
        var sorter = CreateSorter();

        var firstResult = sorter.SortAndSave(inputPath);
        var secondResult = sorter.SortAndSave(inputPath);

        Assert.That(secondResult, Is.EqualTo(firstResult));
        Assert.That(File.ReadAllLines(secondResult), Is.EqualTo(new[] { "1. A", "2. B" }));
    }

    [Test]
    public void SortAndSave_MissingInputFile_ThrowsFileNotFoundException()
    {
        var missingPath = Path.Combine(_workDir, "does_not_exist.txt");

        Assert.Throws<FileNotFoundException>(() => CreateSorter().SortAndSave(missingPath));
    }

    [TestCase(500_000, 50_000)]
    [TestCase(2_000_000, 100_000)]
    public void SortAndSave_MultiChunkRandomFile_ProducesStrictlySortedOutputWithMatchingLineCount(
        long fileSizeBytes,
        long chunkSizeBytes)
    {
        var inputPath = Path.Combine(_workDir, "random_unsorted.txt");
        TestFileGenerator.GenerateRandomBytes(inputPath, fileSizeBytes, seed: 42);

        var expectedLineCount = CountNonEmptyLines(inputPath);
        var resultPath = CreateSorter(chunkSizeBytes).SortAndSave(inputPath);

        AssertFileIsSorted(resultPath, expectedLineCount);
        Assert.That(new FileInfo(resultPath).Length, Is.EqualTo(new FileInfo(inputPath).Length));
        Assert.That(Directory.GetDirectories(_workDir), Is.Empty);
    }

    private string CreateInputFile(string fileName, IEnumerable<string> lines)
    {
        var path = Path.Combine(_workDir, fileName);
        TestFileGenerator.GenerateFromList(path, lines);
        return path;
    }

    private ExternalMergeFileSort<KeyValueFileLine> CreateSorter(long? chunkSizeBytes = null)
    {
        IMerger<KeyValueFileLine> merger = mergerKind switch
        {
            MergerKind.Heap => new HeapMerger<KeyValueFileLine>(),
            MergerKind.TwoWay => new TwoWayRecursiveMerger<KeyValueFileLine>(),
            _ => throw new InvalidOperationException($"Unsupported merger kind: {mergerKind}.")
        };

        var preparator = new FixedSizeChunkPreparator<KeyValueFileLine>(
            KeyValueFileLine.AverageSizeBytes,
            chunkSizeBytes);

        return new ExternalMergeFileSort<KeyValueFileLine>(merger, preparator);
    }

    internal static long CountNonEmptyLines(string path)
    {
        var count = 0L;
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length > 0)
            {
                count++;
            }
        }

        return count;
    }

    internal static void AssertFileIsSorted(string path, long expectedLineCount)
    {
        var lineCount = 0L;
        KeyValueFileLine? previous = null;

        foreach (var rawLine in File.ReadLines(path))
        {
            if (rawLine.Length == 0)
            {
                continue;
            }

            var current = KeyValueFileLine.Parse(rawLine);
            if (previous.HasValue)
            {
                Assert.That(
                    previous.Value.CompareTo(current),
                    Is.LessThanOrEqualTo(0),
                    $"Out-of-order lines at line {lineCount + 1}: '{previous.Value}' came before '{current}'.");
            }

            previous = current;
            lineCount++;
        }

        Assert.That(lineCount, Is.EqualTo(expectedLineCount));
    }
}

public sealed class HeapMergerMultiPassTests
{
    private string _workDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _workDir = Path.Combine(Path.GetTempPath(), $"HeapMergerMultiPassTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_workDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_workDir))
        {
            Directory.Delete(_workDir, recursive: true);
        }
    }

    [Test]
    public void MergeChunks_WhenChunkCountExceedsMaxMergeWays_PerformsMultiPassMergeCorrectly()
    {
        var inputPath = Path.Combine(_workDir, "multipass.txt");
        TestFileGenerator.GenerateRandomBytes(inputPath, maxSizeBytes: 500_000, seed: 123);

        var expectedLineCount = ExternalMergeFileSortTests.CountNonEmptyLines(inputPath);
        var merger = new HeapMerger<KeyValueFileLine>(maxMergeWays: 3);
        var preparator = new FixedSizeChunkPreparator<KeyValueFileLine>(
            KeyValueFileLine.AverageSizeBytes,
            chunkSizeBytes: 25_000);
        var sorter = new ExternalMergeFileSort<KeyValueFileLine>(merger, preparator);

        var resultPath = sorter.SortAndSave(inputPath);

        ExternalMergeFileSortTests.AssertFileIsSorted(resultPath, expectedLineCount);
        Assert.That(Directory.GetDirectories(_workDir), Is.Empty);
    }

    [Test]
    public void Constructor_MaxMergeWaysLessThanTwo_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new HeapMerger<KeyValueFileLine>(maxMergeWays: 1));
    }
}

[Explicit("Generates multi-GB files; run manually for stress testing.")]
[Category("Stress")]
public sealed class ExternalMergeFileSortStressTests
{
    [TestCase(1000, null)]
    [TestCase(1000, 100_000_000L)]
    [TestCase(10000, 500_000_000L)]
    public void HeapMerger_GenerateAndSortLargeFile(int unsortedFileSizeMb, long? chunkSizeBytes)
    {
        RunStressSort(new HeapMerger<KeyValueFileLine>(), unsortedFileSizeMb, chunkSizeBytes);
    }

    [TestCase(1000, null)]
    [TestCase(1000, 100_000_000L)]
    public void TwoWayRecursiveMerger_GenerateAndSortLargeFile(int unsortedFileSizeMb, long? chunkSizeBytes)
    {
        RunStressSort(new TwoWayRecursiveMerger<KeyValueFileLine>(), unsortedFileSizeMb, chunkSizeBytes);
    }

    private static void RunStressSort(IMerger<KeyValueFileLine> merger, int unsortedFileSizeMb, long? chunkSizeBytes)
    {
        var workDir = Path.Combine(Path.GetTempPath(), $"ExternalMergeSortStress_{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);
        try
        {
            var inputPath = Path.Combine(workDir, "unsorted.txt");
            TestFileGenerator.GenerateRandom(inputPath, unsortedFileSizeMb, seed: 42);

            var expectedLineCount = ExternalMergeFileSortTests.CountNonEmptyLines(inputPath);
            var preparator = new FixedSizeChunkPreparator<KeyValueFileLine>(
                KeyValueFileLine.AverageSizeBytes,
                chunkSizeBytes);
            var sorter = new ExternalMergeFileSort<KeyValueFileLine>(merger, preparator);

            var resultPath = sorter.SortAndSave(inputPath);

            ExternalMergeFileSortTests.AssertFileIsSorted(resultPath, expectedLineCount);
        }
        finally
        {
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }
}
