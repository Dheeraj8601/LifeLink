
import { useEffect, useRef, useState } from 'react'
import ChatMessage from './ChatMessage'
import ChatInput from './ChatInput'
import SuggestedQuestions from './SuggestedQuestions'
import chatbotService from '../../services/chatbotService'
import './ChatbotWidget.css'

const initialQuestions = [
    'How can I register as a donor?',
    'I need blood urgently',
    'How can I track my request?',
    'What can you help me with?'
]

function ChatbotWidget() {
    const [isOpen, setIsOpen] = useState(false)
    const [input, setInput] = useState('')
    const [isLoading, setIsLoading] = useState(false)

    const messagesEndRef = useRef(null)

    const [messages, setMessages] = useState([
        {
            id: 1,
            sender: 'bot',
            message: "Hello! 👋 Welcome to LifeLink.\n\nI'm your LifeLink Assistant. I can guide you through donor registration, blood requests, tracking requests, and other platform features.\n\nWhat would you like help with?",
            suggestions: initialQuestions
        }
    ])

    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({
            behavior: 'smooth'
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
            message: trimmedMessage
        }

        setMessages(previous => [...previous, userMessage])
        setInput('')
        setIsLoading(true)

        try {
            // Call ASP.NET Core chatbot API
            const response = await chatbotService.sendMessage(
                trimmedMessage
            )

            const botMessage = {
                id: Date.now() + 1,
                sender: 'bot',
                message: response.message,
                intent: response.intent,
                suggestions: response.suggestedQuestions || []
            }

            setMessages(previous => [...previous, botMessage])
        }
        catch (error) {
            console.error('Chatbot API error:', error)

            const errorMessage = {
                id: Date.now() + 1,
                sender: 'bot',
                message: error.message ||
                    'Sorry, something went wrong. Please try again.',
                suggestions: [
                    'Try again',
                    'What can you help me with?'
                ]
            }

            setMessages(previous => [...previous, errorMessage])
        }
        finally {
            setIsLoading(false)
        }
    }

    const handleSuggestionSelect = (question) => {
        handleSend(question)
    }

    return (
        <>

            {/* Floating Chat Button */}
            {!isOpen && (
                <button
                    type="button"
                    className="chatbot-floating-button"
                    onClick={() => setIsOpen(true)}
                    aria-label="Chat with LifeLink Assistant"
                    title="Chat with LifeLink Assistant"
                >
                    {/* Chat Icon - Inline SVG, no external icon library required */}
                    <svg
                        viewBox="0 0 24 24"
                        width="30"
                        height="30"
                        fill="none"
                        stroke="currentColor"
                        strokeWidth="2"
                        strokeLinecap="round"
                        strokeLinejoin="round"
                        aria-hidden="true"
                    >
                        <path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z" />
                    </svg>

                    <span className="chatbot-online-indicator"></span>

                    <span className="chatbot-tooltip">
                        Chat with LifeLink Assistant
                    </span>
                </button>
            )}


            {/* Chat Window */}
            {isOpen && (
                <div className="chatbot-window">

                    {/* Header */}
                    <div className="chatbot-header">
                        <div className="chatbot-header-info">
                            <div className="chatbot-header-avatar">
                                <i className="bi bi-heart-pulse-fill"></i>
                            </div>

                            <div>
                                <h6>LifeLink Assistant</h6>
                                <span>
                                    <span className="online-dot"></span>
                                    Here to help you
                                </span>
                            </div>
                        </div>

                        <button
                            type="button"
                            className="chatbot-close-button"
                            onClick={() => setIsOpen(false)}
                            aria-label="Close chatbot"
                            title="Close chat"
                        >
                            ×
                        </button>
                    </div>

                    {/* Messages */}
                    <div className="chatbot-messages">
                        {messages.map(message => (
                            <div key={message.id}>
                                <ChatMessage
                                    message={message.message}
                                    sender={message.sender}
                                />

                                {message.sender === 'bot' &&
                                    message.suggestions?.length > 0 && (
                                        <SuggestedQuestions
                                            questions={message.suggestions}
                                            onSelect={handleSuggestionSelect}
                                        />
                                    )}
                            </div>
                        ))}

                        {isLoading && (
                            <div className="chat-message-row bot-row">
                                <div className="chat-avatar">
                                    <i className="bi bi-heart-pulse-fill"></i>
                                </div>

                                <div className="chat-message bot-message">
                                    Typing...
                                </div>
                            </div>
                        )}

                        <div ref={messagesEndRef} />
                    </div>

                    {/* Input */}
                    <div className="chatbot-footer">
                        <ChatInput
                            value={input}
                            onChange={setInput}
                            onSend={handleSend}
                        />

                        <p className="chatbot-footer-note">
                            LifeLink Assistant · Here to guide you
                        </p>
                    </div>

                </div>
            )}
        </>
    )
}

export default ChatbotWidget
