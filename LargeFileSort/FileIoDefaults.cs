using System.Text;

namespace LargeFileSort;

internal static class FileIoDefaults
{
    public const int BufferSizeBytes = 64 * 1024;

    public static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static StreamReader OpenReader(string path, int bufferSize = BufferSizeBytes)
    {
        var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize,
            FileOptions.SequentialScan);

        return new StreamReader(stream, Utf8NoBom, detectEncodingFromByteOrderMarks: true, bufferSize);
    }

    public static StreamWriter OpenWriter(string path, int bufferSize = BufferSizeBytes)
    {
        var stream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize,
            FileOptions.SequentialScan);

        return new StreamWriter(stream, Utf8NoBom, bufferSize);
    }
}
