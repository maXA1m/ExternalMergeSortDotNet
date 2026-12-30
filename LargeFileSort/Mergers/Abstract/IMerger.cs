using LargeFileSort.Entities;

namespace LargeFileSort.Mergers.Abstract;

public interface IMerger<T> where T : IFileLine<T>
{
    string MergeChunks(IReadOnlyList<string> chunks, string tempFolder);
}
