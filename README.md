# LifeLink — Blood Donor & Emergency Request Platform

LifeLink is a platform designed to connect people who need blood with eligible donors nearby. It helps requesters create blood requests, helps donors manage their availability, and supports location-based donor discovery.

The platform is built using ASP.NET Core 10, React, SQL Server, and Clean Architecture, with a focus on secure authentication, location-based donor matching, and reliable request management.

## Business Requirements

### 1. User Registration and Authentication
- Users can register and log in securely.
- Duplicate email registrations must be prevented.
- Authenticated operations must require a valid session.
- Users can log out.

### 2. Donor Profile Management
- Donors have profiles containing relevant information such as blood group and location.
- Donors can view their profiles and manage donation availability.
- Donor verification status is represented in the system.
- Location information supports nearby donor discovery.

### 3. Blood Request Management
- Authenticated users can create blood requests.
- Requests capture blood group, units required, urgency, and location-related details.
- Urgency levels: Normal, Urgent, and Critical.
- Requests have statuses to track their lifecycle.
- Request owners can view and manage their requests.

### 4. Donor Matching
- Find donors matching the requested blood group.
- Matching donors must be available and verified, with valid location data.
- Search is limited by a configurable radius and ordered by proximity.
- Nearby donor results support pagination.
- Matching is a discovery aid; medical compatibility and eligibility must be confirmed by qualified medical professionals.

### 5. Request Responses and Fulfillment
- Donors can respond to blood requests.
- Responses support Pending, Accepted, Rejected, and Withdrawn states.
- Request fulfillment is tracked.
- Invalid state transitions and inconsistent updates must be prevented.

### 6. Security and Data Integrity
- Protect user-specific operations with authentication and authorization.
- Validate incoming data.
- Never store passwords in plain text.
- Enforce ownership for user-specific operations.
- Handle consistency-sensitive database operations safely.
- Keep secrets out of source control.

## Current Implementation

### Backend
- ASP.NET Core 10 Web API
- Clean Architecture (API, Application, Domain, Infrastructure)
- SQL Server and Entity Framework Core (Database First/scaffolding workflow)
- User registration and login
- JWT authentication using Secure, HttpOnly cookies
- Donor profile retrieval and availability updates
- City lookup API
- Blood request/response domain, services, and repositories
- SQL Server `geography` location storage and spatial matching
- Nearby donor search by blood group, availability, verification, and radius
- Rule-based chatbot API for general platform guidance
- Dependency injection for application services

### Frontend
- React + Vite, JavaScript, Bootstrap
- React Router and Axios
- Authentication context
- Registration and login
- Guest/protected routes
- Dashboard and donor profile summary
- City selection and browser geolocation
- Donor availability toggle integrated with the backend
- Floating LifeLink Assistant chatbot widget
- Chat interface with predefined responses and suggested questions
- Loading and error handling for chatbot messages

## LifeLink Assistant — Rule-Based Chatbot (v1.1)

LifeLink includes a rule-based chatbot that helps users understand the platform and navigate its main features.

The chatbot provides predefined responses based on detected user intents. It is designed to offer general guidance about donor registration, blood requests, donor responses, and other platform workflows.

### Chatbot Features
- Floating chatbot button accessible throughout the application.
- Expandable chat interface.
- Responsive chat window.
- Welcome message and suggested questions.
- User and assistant message display.
- Rule-based intent detection using keyword and phrase matching.
- Predefined responses for supported intents.
- Suggested follow-up questions.
- Loading indicator while waiting for the API response.
- Error handling for unsuccessful requests.
- Close and reopen chatbot functionality.
- Tooltip and online indicator on the floating chatbot button.

### Supported Intents

| Intent | Description |
|---|---|
| Greeting | Responds to greetings and welcomes users. |
| RegisterDonor | Explains how to register as a blood donor. |
| CreateBloodRequest | Guides users through creating a blood request. |
| FindBloodRequests | Explains how to find blood requests. |
| DonorResponse | Explains how donors can respond to requests. |
| TrackBloodRequest | Provides general guidance on tracking blood requests. |
| DonorVerification | Explains the donor verification process. |
| DonorAvailability | Explains how donors can manage availability. |
| CancelBloodRequest | Provides guidance on cancelling blood requests. |
| GeneralHelp | Provides general information about LifeLink. |
| Unknown | Handles messages that do not match supported intents. |

### Chatbot Architecture

The chatbot follows the existing Clean Architecture structure.

**Request flow:**

`React Chatbot Widget → chatbotService.js → ChatbotController → IChatbotService → ChatbotService → Intent Detection → Predefined Response`

The frontend sends a message to the backend API. The application service normalizes the input, identifies a supported intent, and returns a response with suggested follow-up questions.

### Chatbot API

**Endpoint**

`POST /api/chatbot/message`

**Sample Request**

```json
{
  "message": "How can I register as a donor?"
}
```

**Sample Response**

```json
{
  "message": "You can register as a donor by creating an account and completing your donor profile with the required information.",
  "intent": "RegisterDonor",
  "suggestedQuestions": [
    "How can I update my availability?",
    "How does donor verification work?"
  ]
}
```

### Key Implementation Files

**Backend**

```text
LifeLink.Application/
├── DTOs/
│   └── Chatbot/
│       ├── ChatMessageRequest.cs
│       └── ChatMessageResponse.cs
├── Interfaces/
│   └── Services/
│       └── IChatbotService.cs
└── Services/
    └── ChatbotService.cs

LifeLink.Api/
└── Controllers/
    └── ChatbotController.cs
```

**Frontend**

```text
LifeLink.Client/src/
├── components/
│   └── chatbot/
│       ├── ChatbotWidget.jsx
│       ├── ChatbotWidget.css
│       ├── ChatMessage.jsx
│       ├── ChatInput.jsx
│       └── SuggestedQuestions.jsx
└── services/
    └── chatbotService.js
```

### Current Chatbot Approach and Limitations
- Uses rule-based keyword and phrase matching.
- Responses are predefined and maintained in the application service.
- Does not require an external AI provider.
- Does not introduce separate chatbot database tables.
- Does not use a separate AI backend.
- Unsupported messages receive a fallback response.
- It does not provide medical advice, determine donor eligibility, or guarantee donor availability.

Future AI-assisted capabilities, including exploration of locally hosted models such as Ollama, will be considered as a separate development milestone.

## Planned Features
- Blood request creation and management UI
- Nearby donor results UI
- Donor response UI
- Request tracking and fulfillment UI
- Real-time notifications with SignalR
- Asynchronous workflows with RabbitMQ
- AI-assisted features using locally hosted models (exploration)
- Additional automated testing and deployment

## Technology Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API |
| Architecture | Clean Architecture |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Frontend | React, Vite, JavaScript |
| UI | Bootstrap |
| HTTP | Axios |
| Authentication | JWT, Secure HttpOnly cookies |
| Real-time (planned) | SignalR |
| Messaging (planned) | RabbitMQ |
| Chatbot | Rule-Based Intent Detection |
| AI (exploration) | Ollama / local models |

## Solution Structure

```text
LifeLink/
│
├── LifeLink.Api/
│   ├── Controllers/
│   ├── DTOs/
│   └── Configuration/
│
├── LifeLink.Application/
│   ├── DTOs/
│   ├── Interfaces/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   └── Security/
│   └── Services/
│
├── LifeLink.Domain/
│   ├── Entities/
│   ├── Enums/
│   └── BusinessRules/
│
├── LifeLink.Infrastructure/
│   ├── Persistence/
│   ├── Repositories/
│   └── Integrations/
│
├── LifeLink.Tests/
│
└── LifeLink.Client/
    └── src/
        ├── components/
        ├── context/
        ├── core/
        ├── pages/
        ├── routes/
        └── services/
```

**Project responsibilities**

- **API** — endpoints, authentication, DTOs, and application configuration.
- **Application** — use cases, services, interfaces, and DTOs.
- **Domain** — entities, enums, and business rules.
- **Infrastructure** — persistence, repositories, and integrations.
- **LifeLink.Tests** — automated tests.
- **LifeLink.Client** — React frontend.

## Running Locally

### Prerequisites
- .NET 10 SDK
- SQL Server
- Node.js and npm
- Git

### Backend

1. Clone the repository.

```bash
git clone <repository-url>
cd LifeLink
```

2. Configure the database connection string and JWT settings in local configuration.
3. Ensure the SQL Server database is available and configured.
4. Run the API from Visual Studio or the .NET CLI.

```bash
dotnet restore
dotnet build
dotnet run --project LifeLink.Api
```

5. Use Swagger if enabled to explore the endpoints.

### Frontend

Open a separate terminal:

```bash
cd LifeLink.Client
npm install
npm run dev
```

Update the frontend API base URL if your local backend URL differs.

## Configuration and Secrets

Do not commit real database credentials, JWT signing keys, API keys, SMTP credentials, or other secrets.

Use:
- .NET User Secrets
- Environment variables
- Local untracked configuration files

The included `appsettings.json` contains placeholders only.

## Project Status

LifeLink is actively developed as a learning and portfolio project. Features are added incrementally, with emphasis on business requirements, architecture, frontend/backend integration, security, and testing.

The v1.1 milestone introduces the rule-based LifeLink Assistant chatbot, providing general platform guidance through a React chat interface and ASP.NET Core API.

## Disclaimer

LifeLink facilitates donor discovery and coordination. It is not a substitute for medical advice, blood-bank procedures, laboratory testing, or professional confirmation of donor-recipient compatibility.
