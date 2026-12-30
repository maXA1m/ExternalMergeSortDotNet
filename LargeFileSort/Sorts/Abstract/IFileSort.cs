using LargeFileSort.Entities;

namespace LargeFileSort.Sorts.Abstract;

public interface IFileSort<T> where T : IFileLine<T>
{
    string SortAndSave(string path);
}
