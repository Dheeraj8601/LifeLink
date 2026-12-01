# LifeLink — Blood Donor & Emergency Request Platform

LifeLink is a full-stack blood donor and emergency request management platform designed to connect people who need blood with eligible donors nearby.

The platform enables requesters to create and manage blood requests, helps donors manage their availability and respond to requests, and provides location-based donor discovery. It also integrates AI-powered assistance to simplify blood request creation and help donors understand their invitations, responses, availability, and commitments.

## Business Requirements

### 1. User Registration and Authentication
- Users can register and log in securely.
- Duplicate email registrations must be prevented.
- Authenticated operations require a valid session.
- Users can log out securely.
- Role-based authorization separates Admin, Donor, and Requester operations.
- JWT authentication uses Secure, HttpOnly cookies.

### 2. Donor Profile Management
- Donors have profiles containing relevant information such as blood group and location.
- Donors can view their profiles and manage donation availability.
- Donor verification status is represented in the system.
- Location information supports nearby donor discovery.
- Donation cooldown rules prevent donors from becoming available before their next eligible donation date.

### 3. Blood Request Management
- Authenticated users can create blood requests.
- Requests capture blood group, units required, urgency, hospital, and location-related details.
- Urgency levels: Normal, Urgent, and Critical.
- Requests have statuses to track their lifecycle.
- Request owners can view and manage their requests.
- Expired requests are handled through scheduled background processing.

### 4. Donor Matching
- Find donors matching the requested blood group.
- Matching donors must be available and verified, with valid location data.
- Search is limited by a configurable radius and ordered by proximity.
- Nearby donor results support pagination.
- SQL Server spatial capabilities support location-based donor discovery.
- Matching is a discovery aid; medical compatibility and eligibility must be confirmed by qualified medical professionals.

### 5. Request Responses and Fulfillment
- Donors can respond to blood requests.
- Responses support Pending, Accepted, Rejected, and Withdrawn states.
- Requesters can invite eligible donors to respond to blood requests.
- Invitation workflows maintain their own status and lifecycle.
- Donation fulfillment can be confirmed and tracked.
- Invalid state transitions and inconsistent updates must be prevented.
- Donation confirmation updates donor donation history and cooldown eligibility.

### 6. Admin Management
- Administrators can review pending donor verification requests.
- Administrators can verify or reject donor profiles.
- Admin dashboard provides platform statistics.
- Administrative operations are protected through role-based authorization.

### 7. Notifications and Background Processing
- Real-time notifications are delivered using SignalR.
- Notification functionality supports invitation, response, and request-related updates.
- Hangfire handles scheduled and background operations.
- Email integration is implemented using MailKit.

### 8. AI-Assisted Features
- AI-assisted blood request information extraction helps requesters populate blood request forms using natural language.
- Extracted information includes blood group, units, hospital details, city, urgency, and required date.
- Users review and correct extracted information before submitting requests.
- A Donor Personal AI Assistant answers questions about the authenticated donor's invitations, responses, availability, active commitments, and workflow consequences.
- The donor assistant uses a tool-calling architecture to retrieve information through existing backend services.
- AI operations respect existing authentication, authorization, and business rules.
- The donor assistant is read-only and cannot accept or decline invitations, submit or withdraw responses, or change donor availability.

### 9. Security and Data Integrity
- Protect user-specific operations with authentication and authorization.
- Validate incoming data.
- Never store passwords in plain text.
- Enforce ownership for user-specific operations.
- Authenticated donor identity is derived from server-side claims, not frontend input or AI-generated values.
- Handle consistency-sensitive database operations safely.
- Keep secrets out of source control.
- Apply controlled access to AI tools and backend services.

## Current Implementation

### Backend
- ASP.NET Core 10 Web API
- Clean Architecture (API, Application, Domain, Infrastructure)
- SQL Server and Entity Framework Core (Database First/scaffolding workflow)
- User registration, login, and logout
- JWT authentication using Secure, HttpOnly cookies
- Role-based authorization
- Donor profile retrieval and availability updates
- Donor verification workflows
- City lookup API
- Blood request creation and management
- Request response and invitation workflows
- Donation fulfillment and confirmation
- Donation cooldown validation
- SQL Server `geography` location storage and spatial matching
- Nearby donor search by blood group, availability, verification, and radius
- Admin dashboard and donor verification APIs
- SignalR real-time notifications
- Hangfire background processing
- MailKit email integration
- Health checks, caching, and rate limiting

### AI Integration
- Ollama local LLM integration using `llama3.2:latest`
- AI Blood Request Assistant (v1.2)
  - Natural-language blood request information extraction
  - Structured extraction and validation
  - Missing-field identification
  - User review before actual request submission
- Donor Personal AI Assistant (v1.3)
  - Natural-language donor assistance
  - Dynamic tool selection and execution
  - Read-only access to authenticated donor information
  - Invitation and response status awareness
  - Availability and active commitment information
  - Workflow consequence explanations
  - Bounded tool execution loop
  - Separation between AI reasoning and existing business logic

### Frontend
- React + Vite, JavaScript, Bootstrap
- React Router and Axios
- Authentication and notification contexts
- Registration and login
- Guest and protected routes
- Role-based dashboards for Admin, Donor, and Requester
- Donor profile summary and availability management
- City selection and browser geolocation
- Blood request creation and management
- AI-assisted blood request form
- Nearby donor discovery
- Donor invitation and response management
- Donation confirmation interfaces
- Real-time notification integration
- Floating public chatbot for guests and non-donor users
- Floating Donor Personal AI Assistant for authenticated donors

## AI Agent Architecture

The Donor Personal AI Assistant uses a tool-calling architecture rather than relying on hardcoded keyword responses.

The interaction flow is:

1. The donor sends a natural-language question.
2. The backend identifies the authenticated donor using JWT claims.
3. The AI provider determines which read-only tool is required.
4. The application validates the requested tool against an allowlist.
5. The corresponding application service retrieves the donor's information.
6. The tool result is provided back to the AI provider.
7. The AI generates a response grounded in the retrieved information.

Available read-only tools:

| Tool | Purpose |
|---|---|
| `GetMyInvitations` | Retrieve received invitations |
| `GetMyPendingInvitations` | Retrieve pending invitations |
| `GetMyResponses` | Retrieve donor request responses |
| `GetMyAvailability` | Check availability and cooldown information |
| `GetMyActiveCommitments` | Retrieve accepted invitations and responses |
| `GetWorkflowConsequences` | Explain authoritative workflow rules |

The AI provider cannot access the database directly. All data retrieval is performed through existing application services.

## Technology Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API |
| Language | C# |
| Architecture | Clean Architecture |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Spatial Data | NetTopologySuite, SQL Server Geography |
| Frontend | React, Vite, JavaScript |
| UI | Bootstrap |
| HTTP Client | Axios |
| Authentication | JWT, Secure HttpOnly cookies |
| Real-time Communication | SignalR |
| Background Jobs | Hangfire |
| Email | MailKit |
| AI Runtime | Ollama |
| AI Model | Llama 3.2 |
| Testing | xUnit |
| API Documentation | Swagger / OpenAPI |
| Version Control | Git and GitHub |

## Solution Structure

```text
LifeLink/
│
├── LifeLink.Api/
│   ├── Controllers/
│   ├── DTOs/
│   ├── Middleware/
│   └── Configuration/
│
├── LifeLink.Application/
│   ├── DTOs/
│   ├── Interfaces/
│   ├── Services/
│   └── Business Logic/
│
├── LifeLink.Domain/
│   ├── Entities/
│   ├── Enums/
│   └── Business Rules/
│
├── LifeLink.Infrastructure/
│   ├── Persistence/
│   ├── Repositories/
│   ├── AI/
│   ├── Email/
│   └── BackgroundJobs/
│
├── LifeLink.Tests/
│
└── LifeLink.Client/
    ├── src/
    │   ├── components/
    │   ├── core/
    │   └── features/
    │       ├── authentication/
    │       ├── dashboard/
    │       ├── donors/
    │       ├── bloodRequests/
    │       ├── notifications/
    │       └── donorAgent/
    │
└── LifeLink.slnx
```

## Running Locally

### Prerequisites
- .NET 10 SDK
- SQL Server
- Node.js and npm
- Git
- Ollama

### 1. Clone the Repository

```bash
git clone <YOUR_REPOSITORY_URL>
cd LifeLink
```

### 2. Backend Setup

1. Configure the SQL Server connection string in local configuration.
2. Configure JWT settings and other required application settings.
3. Configure Ollama settings, including the local base URL and model name.
4. Configure SMTP settings if email functionality is required.
5. Restore dependencies and build the solution.

```bash
dotnet restore
dotnet build LifeLink.slnx
```

Run the API from Visual Studio or the .NET CLI:

```bash
dotnet run --project LifeLink.Api
```

Use Swagger if enabled to explore the API endpoints.

### 3. Frontend Setup

```bash
cd LifeLink.Client
npm install
npm run dev
```

Update the frontend API base URL if your local backend URL differs.

### 4. AI Setup

Install Ollama and pull the configured model:

```bash
ollama pull llama3.2:latest
```

Start the Ollama service:

```bash
ollama serve
```

Ensure the backend Ollama configuration points to the running local Ollama instance.

## Configuration and Secrets

Do not commit real database credentials, JWT signing keys, API keys, SMTP credentials, or other secrets.

Use:
- .NET User Secrets
- Environment variables
- Local untracked configuration files

The repository should contain placeholders only. Never commit production credentials or private configuration.

## Project Roadmap

LifeLink is actively developed. Potential future improvements include:

- Enhanced automated integration and end-to-end testing
- AI assistant conversation history
- More advanced AI-assisted donor workflows
- Improved deployment automation and CI/CD
- Production monitoring and observability
- Performance and scalability improvements
- Additional security hardening

## Project Milestones

| Version | Milestone |
|---|---|
| v1.0 | Core LifeLink platform |
| v1.1 | Rule-Based Chatbot |
| v1.2 | AI Blood Request Assistant |
| v1.3 | Donor Personal AI Assistant |

## Project Status

LifeLink is an actively developed full-stack learning and portfolio project.

The project demonstrates practical implementation of Clean Architecture, REST APIs, authentication, spatial database queries, real-time communication, background processing, AI integration, and tool-using AI agents.

Development is organized around incremental milestones, with emphasis on maintainable architecture, business rules, security, and frontend/backend integration.

## Disclaimer

LifeLink facilitates donor discovery and coordination. It is not a substitute for medical advice, blood-bank procedures, laboratory testing, or professional confirmation of donor-recipient compatibility. All donor eligibility and medical compatibility decisions must be confirmed by qualified medical professionals.
