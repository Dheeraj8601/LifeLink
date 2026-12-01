namespace LifeLink.Application.DTOs.DonorAgent;

public class DonorAgentMessageResponse
{
    public string Message { get; set; } = string.Empty;

    public bool Success { get; set; }

    public List<string> ToolsUsed { get; set; } = [];
}