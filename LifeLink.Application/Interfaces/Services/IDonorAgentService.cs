using LifeLink.Application.DTOs.DonorAgent;

namespace LifeLink.Application.Interfaces.Services;

public interface IDonorAgentService
{
    Task<DonorAgentMessageResponse> ProcessMessageAsync(
        int donorUserId,
        DonorAgentMessageRequest request,
        CancellationToken cancellationToken = default);
}