
function ChatInput({ value, onChange, onSend }) {
    const handleSubmit = (event) => {
        event.preventDefault()

        if (!value.trim()) return

        onSend(value.trim())
    }

    return (
        <form className="chat-input-container" onSubmit={handleSubmit}>
            <input
                type="text"
                className="chat-input"
                placeholder="Type your message..."
                value={value}
                onChange={(event) => onChange(event.target.value)}
                maxLength={500}
                aria-label="Chat message"
            />

            <button
                type="submit"
                className="chat-send-button"
                disabled={!value.trim()}
                aria-label="Send message"
            >
                <i className="bi bi-send-fill"></i>
            </button>
        </form>
    )
}

export default ChatInput
