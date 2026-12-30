using LargeFileSort.Entities;
using TestFileGeneratorTool;

namespace Tests;

public sealed class TestFileGeneratorTests
{
    private string _workDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _workDir = Path.Combine(Path.GetTempPath(), $"TestFileGeneratorTests_{Guid.NewGuid():N}");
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
    public void GenerateRandomBytes_CreatesValidLinesWithDuplicateStringParts()
    {
        var filePath = Path.Combine(_workDir, "generated.txt");

        TestFileGenerator.GenerateRandomBytes(filePath, maxSizeBytes: 250_000, seed: 7, maxStringLength: 64);

        var lines = File.ReadAllLines(filePath);
        Assert.That(lines, Is.Not.Empty);
        Assert.That(new FileInfo(filePath).Length, Is.LessThanOrEqualTo(250_000));

        var parsed = lines.Select(KeyValueFileLine.Parse).ToList();
        var distinctValues = parsed.Select(item => item.Value.ToString()).Distinct(StringComparer.Ordinal).Count();

        Assert.That(distinctValues, Is.LessThan(parsed.Count), "Expected generated test data to include duplicate string parts.");
    }

    [Test]
    public void GenerateFromList_OverwritingLargerFile_TruncatesPreviousContent()
    {
        var filePath = Path.Combine(_workDir, "overwrite.txt");
        TestFileGenerator.GenerateFromList(filePath, ["1. First very long line", "2. Second very long line", "3. Third very long line"]);

        TestFileGenerator.GenerateFromList(filePath, ["1. Short"]);

        Assert.That(File.ReadAllLines(filePath), Is.EqualTo(new[] { "1. Short" }));
    }
}
