
using LifeLink.Application.DTOs.Chatbot;

namespace LifeLink.Application.Interfaces.Services;

public interface IChatbotService
{
    ChatMessageResponse GetResponse(ChatMessageRequest request);
}
