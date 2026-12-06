namespace E_Commerce.Application.Common.Specifications
{
    /// Returned by AddInclude. Its only job is to make ThenInclude available (and type-safe).
    /// TProperty is the navigation type just included, so ThenInclude's lambda starts from it.
    public interface IIncludeBuilder<out TProperty>
    {
        IncludeNode Node { get; }
    }

    /// Opaque handle: callers can hold it but can't read or change anything on it.
    public sealed class IncludeNode
    {
        private readonly List<string> _sink;

        internal IncludeNode(List<string> sink, string path)
        {
            _sink = sink;
            Path = path;
            if (!sink.Contains(path)) sink.Add(path);   // register in the specification's list
        }

        internal string Path { get; }

        internal IncludeNode Child(string segment) => new(_sink, $"{Path}.{segment}");
    }

    internal sealed class IncludeBuilder<TProperty>(IncludeNode node) : IIncludeBuilder<TProperty>
    {
        public IncludeNode Node { get; } = node;
    }
}
