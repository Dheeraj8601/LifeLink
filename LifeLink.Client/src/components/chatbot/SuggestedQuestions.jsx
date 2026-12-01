
function SuggestedQuestions({ questions, onSelect }) {
    return (
        <div className="chat-suggestions">
            {questions.map((question, index) => (
                <button
                    key={index}
                    type="button"
                    className="chat-suggestion-button"
                    onClick={() => onSelect(question)}
                >
                    {question}
                    <i className="bi bi-arrow-up-right ms-2"></i>
                </button>
            ))}
        </div>
    )
}

export default SuggestedQuestions
