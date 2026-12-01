namespace LifeLink.Application.Interfaces.Services;

public interface IDonorAgentToolService
{
    Task<object> ExecuteReadOnlyToolAsync(
        string toolName,
        int donorUserId,
        CancellationToken cancellationToken = default);
}