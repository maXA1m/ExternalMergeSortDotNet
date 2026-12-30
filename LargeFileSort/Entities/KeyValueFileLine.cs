using System.Globalization;

namespace LargeFileSort.Entities;

public readonly record struct KeyValueFileLine : IFileLine<KeyValueFileLine>
{
    private const string Separator = ". ";

    private readonly long _number;
    private readonly int _valueStartIndex;

    public const int AverageSizeBytes = 200;

    private KeyValueFileLine(string originalLine, long number, int valueStartIndex)
    {
        OriginalLine = originalLine;
        _number = number;
        _valueStartIndex = valueStartIndex;
    }

    public string OriginalLine { get; }

    public long Number => _number;

    public ReadOnlySpan<char> Value => OriginalLine.AsSpan(_valueStartIndex);

    public static KeyValueFileLine Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var separatorIndex = line.IndexOf(Separator, StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            throw new FormatException($"Line does not match the expected '<Number>. <String>' format: '{line}'.");
        }

        if (!long.TryParse(line.AsSpan(0, separatorIndex), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            throw new FormatException($"Line does not start with a valid integer key: '{line}'.");
        }

        return new KeyValueFileLine(line, number, separatorIndex + Separator.Length);
    }

    public int CompareTo(KeyValueFileLine other)
    {
        var valueComparison = Value.CompareTo(other.Value, StringComparison.Ordinal);
        if (valueComparison != 0)
        {
            return valueComparison;
        }

        return _number.CompareTo(other._number);
    }

    public static bool operator <(KeyValueFileLine left, KeyValueFileLine right) => left.CompareTo(right) < 0;

    public static bool operator <=(KeyValueFileLine left, KeyValueFileLine right) => left.CompareTo(right) <= 0;

    public static bool operator >(KeyValueFileLine left, KeyValueFileLine right) => left.CompareTo(right) > 0;

    public static bool operator >=(KeyValueFileLine left, KeyValueFileLine right) => left.CompareTo(right) >= 0;

    public override string ToString() => OriginalLine;
}
