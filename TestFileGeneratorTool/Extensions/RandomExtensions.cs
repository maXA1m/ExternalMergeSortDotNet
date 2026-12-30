namespace TestFileGeneratorTool.Extensions;

public static class RandomExtensions
{
    public static string NextString(this Random random, string allowedChars, int minLength, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentException.ThrowIfNullOrEmpty(allowedChars);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minLength);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, minLength);

        var length = random.Next(minLength, maxLength + 1);
        return string.Create(length, (random, allowedChars), static (span, state) =>
        {
            var (rng, chars) = state;
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = chars[rng.Next(chars.Length)];
            }
        });
    }

    public static IEnumerable<string> NextStrings(this Random random, string allowedChars, int minLength, int maxLength, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        for (var i = 0; i < count; i++)
        {
            yield return random.NextString(allowedChars, minLength, maxLength);
        }
    }
}
