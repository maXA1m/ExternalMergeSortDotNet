using LargeFileSort.Entities;

namespace Tests;

public sealed class KeyValueFileLineTests
{
    [Test]
    public void Parse_ValidLine_ExtractsNumberAndValue()
    {
        var line = KeyValueFileLine.Parse("415. Apple");

        Assert.That(line.OriginalLine, Is.EqualTo("415. Apple"));
        Assert.That(line.Number, Is.EqualTo(415));
        Assert.That(line.Value.ToString(), Is.EqualTo("Apple"));
    }

    [Test]
    public void Parse_ValueContainingSeparator_SplitsOnFirstSeparator()
    {
        var line = KeyValueFileLine.Parse("42. Dr. Smith. Junior");

        Assert.That(line.Number, Is.EqualTo(42));
        Assert.That(line.Value.ToString(), Is.EqualTo("Dr. Smith. Junior"));
    }

    [Test]
    public void Parse_LargeNumberExceedingIntMaxValue_Succeeds()
    {
        var line = KeyValueFileLine.Parse("9000000000. Large number");

        Assert.That(line.Number, Is.EqualTo(9_000_000_000L));
        Assert.That(line.Value.ToString(), Is.EqualTo("Large number"));
    }

    [TestCase("")]
    [TestCase("no separator here")]
    [TestCase(". missing number")]
    [TestCase("abc. non-numeric")]
    public void Parse_MalformedLine_ThrowsFormatException(string input)
    {
        Assert.Throws<FormatException>(() => KeyValueFileLine.Parse(input));
    }

    [Test]
    public void CompareTo_ComparesValueFirstThenNumber()
    {
        var apple1 = KeyValueFileLine.Parse("1. Apple");
        var apple2 = KeyValueFileLine.Parse("2. Apple");
        var apple10 = KeyValueFileLine.Parse("10. Apple");
        var banana1 = KeyValueFileLine.Parse("1. Banana");

        Assert.That(apple1.CompareTo(apple2), Is.LessThan(0));
        Assert.That(apple2.CompareTo(apple10), Is.LessThan(0));
        Assert.That(apple10.CompareTo(banana1), Is.LessThan(0));
        Assert.That(apple1.CompareTo(KeyValueFileLine.Parse("1. Apple")), Is.EqualTo(0));
        Assert.That(apple1 < apple2, Is.True);
        Assert.That(apple1 <= KeyValueFileLine.Parse("1. Apple"), Is.True);
        Assert.That(banana1 > apple10, Is.True);
        Assert.That(banana1 >= KeyValueFileLine.Parse("1. Banana"), Is.True);
    }
}
