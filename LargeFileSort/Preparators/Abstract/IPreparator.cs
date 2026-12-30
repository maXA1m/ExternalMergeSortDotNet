using LargeFileSort.Entities;

namespace LargeFileSort.Preparators.Abstract;

public interface IPreparator<T> where T : IFileLine<T>
{
    IReadOnlyList<string> PrepareChunks(string path, string tempFolder);
}
