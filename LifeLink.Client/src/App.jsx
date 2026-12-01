
import AppRoutes from './routes/AppRoutes'
import ChatbotWidget from './components/chatbot/ChatbotWidget'
import './App.css'
import { useAuth } from './features/authentication/context/AuthContext'

function App() {
    const { user, isLoading } = useAuth();

    const userRole = String(user?.Role ?? user?.role ?? '')
        .trim()
        .toLowerCase()

    const isDonor = userRole === 'donor'

    return (
        <>
            <AppRoutes />

            {!isLoading && !isDonor && <ChatbotWidget />}
        </>
    )
}

export default App