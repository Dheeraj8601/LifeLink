
namespace LifeLink.Application.DTOs.Chatbot;

public class ChatMessageResponse
{
    public string Message { get; set; } = string.Empty;

    public string Intent { get; set; } = string.Empty;

    public List<string> SuggestedQuestions { get; set; } = [];
}
