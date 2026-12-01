
function ChatMessage({ message, sender }) {
    const isBot = sender === 'bot'

    return (
        <div className={`chat-message-row ${isBot ? 'bot-row' : 'user-row'}`}>
            {isBot && (
                <div className="chat-avatar">
                    <i className="bi bi-heart-pulse-fill"></i>
                </div>
            )}

            <div className={`chat-message ${isBot ? 'bot-message' : 'user-message'}`}>
                {message}
            </div>
        </div>
    )
}

export default ChatMessage
