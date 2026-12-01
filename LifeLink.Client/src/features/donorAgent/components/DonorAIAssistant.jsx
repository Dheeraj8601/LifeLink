
import { useEffect, useRef, useState } from 'react'

import donorAgentService from '../services/donorAgentService'

import './DonorAIAssistant.css'

const suggestedQuestions = [
    'Do I have any pending invitations?',
    'What requests have I responded to?',
    'Am I currently available to donate?',
    'Do I have any active commitments?',
    'What are the consequences of declining an invitation?',
]

function DonorAIAssistant() {
    const [isOpen, setIsOpen] = useState(false)
    const [input, setInput] = useState('')
    const [isLoading, setIsLoading] = useState(false)

    const messagesEndRef = useRef(null)

    const [messages, setMessages] = useState([
        {
            id: 1,
            sender: 'assistant',
            message:
                "Hello! 👋 I'm your LifeLink Donor Assistant.\n\n" +
                "I can help you understand your invitations, responses, " +
                "availability, active commitments and donation workflow rules.\n\n" +
                "What would you like to know?",
        },
    ])

    // Automatically scroll to the latest message.
    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({
            behavior: 'smooth',
        })
    }, [messages, isLoading])

    const handleSend = async (message) => {
        const trimmedMessage = message.trim()

        if (!trimmedMessage || isLoading) {
            return
        }

        const userMessage = {
            id: Date.now(),
            sender: 'user',
            message: trimmedMessage,
        }

        setMessages(previous => [...previous, userMessage])
        setInput('')
        setIsLoading(true)

        try {
            const response = await donorAgentService.sendMessage(
                trimmedMessage
            )

            const assistantMessage = {
                id: Date.now() + 1,
                sender: 'assistant',
                message: response.message,
                toolsUsed: response.toolsUsed || [],
                isError: !response.success,
            }

            setMessages(previous => [
                ...previous,
                assistantMessage,
            ])
        } catch (error) {
            console.error('Donor AI Assistant error:', error)

            const errorMessage = {
                id: Date.now() + 1,
                sender: 'assistant',
                message:
                    error.message ||
                    'Sorry, I could not process your question. Please try again.',
                isError: true,
            }

            setMessages(previous => [
                ...previous,
                errorMessage,
            ])
        } finally {
            setIsLoading(false)
        }
    }

    const handleSubmit = (event) => {
        event.preventDefault()
        handleSend(input)
    }

    const handleSuggestionClick = (question) => {
        handleSend(question)
    }

    return (
        <>
            {/* Floating assistant button */}
            {!isOpen && (
                <button
                    type="button"
                    className="donor-ai-floating-button"
                    onClick={() => setIsOpen(true)}
                    aria-label="Open Donor AI Assistant"
                    title="Donor AI Assistant"
                >
                    <i className="bi bi-robot"></i>
                    <span className="donor-ai-online-indicator"></span>
                </button>
            )}

            {/* Assistant chat window */}
            {isOpen && (
                <section
                    className="donor-ai-window"
                    aria-label="Donor AI Assistant"
                >
                    {/* Header */}
                    <header className="donor-ai-header">
                        <div className="donor-ai-header-info">
                            <div className="donor-ai-avatar">
                                <i className="bi bi-robot"></i>
                            </div>

                            <div>
                                <h6>Donor AI Assistant</h6>
                                <span>
                                    <span className="donor-ai-status-dot"></span>
                                    LifeLink personal assistant
                                </span>
                            </div>
                        </div>

                        <button
                            type="button"
                            className="donor-ai-close-button"
                            onClick={() => setIsOpen(false)}
                            aria-label="Close assistant"
                        >
                            ×
                        </button>
                    </header>

                    {/* Conversation */}
                    <div className="donor-ai-messages">
                        {messages.map(message => (
                            <div
                                key={message.id}
                                className={`donor-ai-message-row ${
                                    message.sender === 'user'
                                        ? 'donor-ai-user-row'
                                        : 'donor-ai-assistant-row'
                                }`}
                            >
                                {message.sender === 'assistant' && (
                                    <div className="donor-ai-message-avatar">
                                        <i className="bi bi-robot"></i>
                                    </div>
                                )}

                                <div
                                    className={`donor-ai-message ${
                                        message.sender === 'user'
                                            ? 'donor-ai-user-message'
                                            : 'donor-ai-assistant-message'
                                    } ${message.isError ? 'donor-ai-error-message' : ''}`}
                                >
                                    {message.message}
                                </div>
                            </div>
                        ))}

                        {/* Loading indicator */}
                        {isLoading && (
                            <div className="donor-ai-message-row donor-ai-assistant-row">
                                <div className="donor-ai-message-avatar">
                                    <i className="bi bi-robot"></i>
                                </div>

                                <div className="donor-ai-message donor-ai-assistant-message">
                                    <span className="donor-ai-typing">
                                        Thinking
                                        <span>.</span>
                                        <span>.</span>
                                        <span>.</span>
                                    </span>
                                </div>
                            </div>
                        )}

                        <div ref={messagesEndRef} />
                    </div>

                    {/* Suggested questions */}
                    {messages.length === 1 && !isLoading && (
                        <div className="donor-ai-suggestions">
                            <p>Try asking:</p>

                            {suggestedQuestions.map(question => (
                                <button
                                    key={question}
                                    type="button"
                                    className="donor-ai-suggestion-button"
                                    onClick={() =>
                                        handleSuggestionClick(question)
                                    }
                                    disabled={isLoading}
                                >
                                    {question}
                                </button>
                            ))}
                        </div>
                    )}

                    {/* Message input */}
                    <footer className="donor-ai-footer">
                        <form
                            className="donor-ai-input-container"
                            onSubmit={handleSubmit}
                        >
                            <input
                                type="text"
                                className="donor-ai-input"
                                placeholder="Ask about your donor activity..."
                                value={input}
                                onChange={event =>
                                    setInput(event.target.value)
                                }
                                disabled={isLoading}
                                maxLength={1500}
                                aria-label="Message"
                            />

                            <button
                                type="submit"
                                className="donor-ai-send-button"
                                disabled={!input.trim() || isLoading}
                                aria-label="Send message"
                            >
                                <i className="bi bi-send-fill"></i>
                            </button>
                        </form>

                        <p className="donor-ai-footer-note">
                            AI-generated responses · Verify important
                            information with LifeLink records.
                        </p>
                    </footer>
                </section>
            )}
        </>
    )
}

export default DonorAIAssistant
