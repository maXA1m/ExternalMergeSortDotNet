using LargeFileSort.Entities;
using LargeFileSort.Preparators;
using TestFileGeneratorTool;

namespace Tests;

public sealed class FixedSizeChunkPreparatorTests
{
    private string _workDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _workDir = Path.Combine(Path.GetTempPath(), $"FixedSizeChunkPreparatorTests_{Guid.NewGuid():N}");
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
    public void PrepareChunks_FileWithDuplicatesLargerThanChunk_PreservesAllBytes()
    {
        const int chunkSizeBytes = 100_000;
        var line = $"123123112. {new string('A', 1_500)}";

        var preparator = new FixedSizeChunkPreparator<KeyValueFileLine>(line.Length + 1, chunkSizeBytes);
        var tempPath = Path.Combine(_workDir, "chunks");
        var filePath = Path.Combine(_workDir, "duplicates.txt");

        TestFileGenerator.GenerateFromLine(filePath, chunkSizeBytes * 10, line);

        var chunks = preparator.PrepareChunks(filePath, tempPath);

        Assert.That(chunks.Count, Is.GreaterThan(1));
        Assert.That(
            chunks.Sum(path => new FileInfo(path).Length),
            Is.EqualTo(new FileInfo(filePath).Length));
    }

    [Test]
    public void PrepareChunks_SmallFileSmallerThanAverageLineSize_ProducesSingleSortedChunk()
    {
        var preparator = new FixedSizeChunkPreparator<KeyValueFileLine>(
            averageLineSizeBytes: KeyValueFileLine.AverageSizeBytes,
            chunkSizeBytes: 10_000);
        var tempPath = Path.Combine(_workDir, "chunks");
        var filePath = Path.Combine(_workDir, "tiny.txt");

        TestFileGenerator.GenerateFromList(filePath, ["3. C", "1. A", "2. B", "4. D", "5. E"]);

        var chunks = preparator.PrepareChunks(filePath, tempPath);

        Assert.That(chunks, Has.Count.EqualTo(1));
        Assert.That(File.ReadAllLines(chunks[0]), Is.EqualTo(new[] { "1. A", "2. B", "3. C", "4. D", "5. E" }));
    }

    [TestCase(0, 1024L)]
    [TestCase(-10, 1024L)]
    [TestCase(200, 0L)]
    [TestCase(200, -100L)]
    public void Constructor_InvalidSizes_ThrowsArgumentOutOfRangeException(int averageLineSizeBytes, long? chunkSizeBytes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new FixedSizeChunkPreparator<KeyValueFileLine>(averageLineSizeBytes, chunkSizeBytes));
    }
}
