namespace E_Commerce.Application.Common.Specifications;

/// <summary>
/// Lets <c>AddInclude</c> be followed by a type-safe <c>ThenInclude</c>.
/// </summary>
internal interface IIncludeBuilder<out TProperty>
{
    IncludeNode Node { get; }
}

/// <summary>
/// A position in an include path. It adds its path to the specification's list when created.
/// </summary>
internal sealed class IncludeNode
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

/// <summary>
/// Carries the current include node between calls.
/// </summary>
internal sealed class IncludeBuilder<TProperty>(IncludeNode node) : IIncludeBuilder<TProperty>
{
    public IncludeNode Node { get; } = node;
}
