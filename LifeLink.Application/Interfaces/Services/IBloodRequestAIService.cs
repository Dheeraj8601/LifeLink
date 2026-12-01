using LifeLink.Application.DTOs.AI;

namespace LifeLink.Application.Interfaces.Services;

public interface IBloodRequestAIService
{
    Task<ExtractBloodRequestResponse> ExtractBloodRequestAsync(
        ExtractBloodRequestRequest request,
        CancellationToken cancellationToken = default);
}