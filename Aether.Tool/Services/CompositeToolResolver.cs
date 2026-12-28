namespace Aether.Tool.Services;

public sealed class CompositeToolResolver : IToolResolver
{
    private readonly IReadOnlyList<IToolResolver> _resolvers;

    public CompositeToolResolver(params IToolResolver[] resolvers)
    {
        _resolvers = resolvers ?? throw new ArgumentNullException(nameof(resolvers));
    }

    public async Task<string?> ResolveVerifiedAsync(
        string toolId,
        CancellationToken cancellationToken = default)
    {
        foreach (var resolver in _resolvers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = await resolver.ResolveVerifiedAsync(toolId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(path))
                return path;
        }

        return null;
    }
}
