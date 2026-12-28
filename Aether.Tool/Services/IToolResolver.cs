namespace Aether.Tool.Services;

public interface IToolResolver
{
    Task<string?> ResolveVerifiedAsync(
        string toolId,
        CancellationToken cancellationToken = default);
}
