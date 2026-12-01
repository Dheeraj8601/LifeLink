using LifeLink.Application.DTOs.DonorAgent;

namespace LifeLink.Application.Interfaces.Services;

public interface IDonorAgentProvider
{
    Task<DonorAgentDecision> GetDecisionAsync(
        IReadOnlyList<DonorAgentChatMessage> messages,
        CancellationToken cancellationToken = default);
}