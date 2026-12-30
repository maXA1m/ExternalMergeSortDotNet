namespace LargeFileSort.Entities;

public interface IFileLine<TSelf> : IComparable<TSelf>
    where TSelf : IFileLine<TSelf>
{
    string OriginalLine { get; }

    static abstract TSelf Parse(string line);
}
