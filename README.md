# LifeLink — Blood Donor & Emergency Request Platform

LifeLink is a platform designed to connect people who need blood with eligible donors nearby. It helps requesters create and manage blood requests, enables donors to manage their availability, and supports location-based donor discovery.

The platform also includes real-time notifications, automated background workflows, a rule-based chatbot, and an AI-powered Blood Request Assistant that uses locally hosted language models to extract structured information from natural-language descriptions.

## Business Requirements

### 1. User Registration and Authentication
- Users can register and log in securely.
- Duplicate email registrations must be prevented.
- Authenticated operations require a valid session.
- Users can log out.
- Password reset functionality is supported through secure email-based workflows.

### 2. Donor Profile Management
- Donors have profiles containing relevant information such as blood group and location.
- Donors can view their profiles and manage donation availability.
- Donor verification status is represented in the system.
- Location information supports nearby donor discovery.

### 3. Blood Request Management
- Authenticated users can create blood requests.
- Requests capture blood group, units required, urgency, hospital, and location-related details.
- Urgency levels: Normal, Urgent, and Critical.
- Requests have statuses to track their lifecycle.
- Request owners can view and manage their requests.
- Request cancellation and reopening workflows are supported.

### 4. Donor Matching
- Find donors matching the requested blood group.
- Matching donors must be available and verified, with valid location data.
- Search is limited by a configurable radius and ordered by proximity.
- Nearby donor results support pagination.
- Matching is a discovery aid; medical compatibility and eligibility must be confirmed by qualified medical professionals.

### 5. Request Responses and Fulfillment
- Donors can respond to blood requests.
- Responses support Pending, Accepted, Rejected, and Withdrawn states.
- Invalid state transitions are prevented.
- Request fulfillment is tracked.
- Donation confirmation and fulfillment workflows are supported.
- Consistency-sensitive operations are handled safely.

### 6. Notifications and Background Processing
- Users receive notifications for relevant request and response activities.
- Real-time notification delivery is supported using SignalR.
- Background jobs handle scheduled and asynchronous workflows using Hangfire.
- Email notifications are supported through MailKit.

### 7. AI-Assisted Blood Request Creation
- Requesters can describe their blood requirements using natural language.
- A locally hosted language model extracts structured blood request information.
- Extracted fields can automatically populate the existing blood request form.
- Requesters can review and edit extracted information.
- Missing information can be entered manually.
- A request is created only after explicit requester confirmation through the existing workflow.
- AI extraction does not bypass authentication, validation, or existing business rules.

### 8. Security and Data Integrity
- Protect user-specific operations with authentication and authorization.
- Validate incoming data.
- Never store passwords in plain text.
- Enforce ownership for user-specific operations.
- Handle consistency-sensitive database operations safely.
- Apply rate limiting to protect API endpoints.
- Keep secrets out of source control.

## Current Implementation

### Backend
- ASP.NET Core 10 Web API.
- Clean Architecture with separate API, Application, Domain, and Infrastructure projects.
- SQL Server database with Entity Framework Core using a Database First/scaffolding workflow.
- User registration, login, logout, and password reset.
- JWT authentication using Secure, HttpOnly cookies.
- Donor profile management and availability updates.
- Admin donor verification and rejection.
- City lookup APIs.
- Blood request creation and management.
- Donor response management and status transitions.
- Donation fulfillment and confirmation workflows.
- Location-based donor matching using SQL Server `geography` and spatial queries.
- Nearby donor discovery with radius filtering and pagination.
- Real-time notifications using SignalR.
- Background job processing using Hangfire.
- Email integration using MailKit.
- Rule-based chatbot for common user queries.
- AI Blood Request Assistant using Ollama.
- API rate limiting.
- In-memory caching with cache invalidation.
- Health check endpoints, including application and database health checks.

### Frontend
- React + Vite with JavaScript.
- Bootstrap-based UI.
- React Router for navigation.
- Axios for API communication.
- Authentication context and protected routes.
- Registration, login, and password reset interfaces.
- Dashboard and donor profile summary.
- Donor profile and availability management.
- City selection and browser geolocation.
- Blood request creation and management.
- Donor discovery and request response workflows.
- Real-time notification interface.
- Rule-based chatbot widget.
- AI-assisted blood request form with automatic field extraction and manual review.

## AI Blood Request Assistant — v1.2

The AI Blood Request Assistant allows requesters to describe their blood requirements in natural language instead of manually entering every field.

### Technology
- Ollama — local LLM runtime.
- Llama 3.2 (`llama3.2:latest`) — language model.
- ASP.NET Core Web API — AI integration endpoint.
- React — frontend integration.

### Workflow

1. The requester enters a natural-language description of the blood requirement.
2. The backend sends the description to the locally hosted Ollama model.
3. The model extracts structured information such as:
   - Blood group
   - Units required
   - Hospital name
   - Hospital address
   - City name
   - Urgency
   - Required date
4. The backend validates and normalizes the extracted information.
5. The frontend automatically populates matching fields in the existing blood request form.
6. Missing information is identified and displayed to the requester.
7. The requester manually completes missing fields and reviews the extracted information.
8. The requester explicitly submits the form.
9. The existing blood request creation workflow handles validation and request creation.

### API Endpoint

`POST /api/ai/blood-requests/extract`

Example request:

```json
{
  "description": "We urgently need 2 units of O positive blood at Manipal Hospital tomorrow, Udupi city."
}
```

Example response:

```json
{
  "bloodGroup": "O+",
  "unitsRequired": 2,
  "hospitalName": "Manipal Hospital",
  "hospitalAddress": null,
  "cityName": "Udupi",
  "urgency": "Urgent",
  "requiredDate": "2026-12-02",
  "missingFields": [
    "hospitalAddress"
  ],
  "clarificationQuestion": null,
  "requiresConfirmation": true
}
```

**Important design decisions:**
- AI is used only for information extraction.
- AI never creates a blood request automatically.
- The requester must review and confirm the information.
- Missing fields can be completed manually.
- The extracted city name is matched against the existing city records; the frontend uses the corresponding city ID.
- The existing blood request API and business rules remain responsible for creating requests.
- `RequiredDate` is currently extracted for informational display; it is not persisted by the existing blood request creation API.

## Technology Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API |
| Language | C# |
| Architecture | Clean Architecture |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Spatial Queries | SQL Server Geography, NetTopologySuite |
| Frontend | React, Vite, JavaScript |
| UI | Bootstrap |
| Routing | React Router |
| HTTP Client | Axios |
| Authentication | JWT, Secure HttpOnly Cookies |
| Real-time Communication | SignalR |
| Background Jobs | Hangfire |
| Email | MailKit |
| AI Runtime | Ollama |
| AI Model | Llama 3.2 |
| API Documentation | Swagger / OpenAPI |
| Testing | xUnit |

## Solution Structure

```text
LifeLink/
│
├── LifeLink.Api/
│   ├── Controllers/
│   ├── Middleware/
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
│   ├── Email/
│   ├── AI/
│   └── BackgroundJobs/
│
├── LifeLink.Tests/
│
└── LifeLink.Client/
    ├── src/
    │   ├── components/
    │   ├── features/
    │   ├── services/
    │   ├── context/
    │   └── core/
    └── package.json
```

## Running Locally

### Prerequisites

- .NET 10 SDK
- SQL Server
- SQL Server Management Studio (optional)
- Node.js and npm
- Git
- Ollama (required for AI-assisted blood request extraction)

### 1. Clone the Repository

```bash
git clone https://github.com/Dheeraj8601/LifeLink.git
cd LifeLink
```

### 2. Backend Configuration

Configure the database connection string, JWT settings, email settings, and other required application settings using .NET User Secrets or environment variables.

Configure Ollama in local application configuration:

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama3.2:latest",
    "TimeoutSeconds": 120
  }
}
```

Do not commit real credentials or secrets.

### 3. Start Ollama

Install Ollama and download the model:

```bash
ollama pull llama3.2
```

Start the Ollama service:

```bash
ollama serve
```

Verify the downloaded model:

```bash
ollama list
```

The default Ollama endpoint is:

```text
http://localhost:11434
```

### 4. Run the Backend

From the solution directory:

```bash
dotnet restore
dotnet build
```

Run the API:

```bash
dotnet run --project LifeLink.Api
```

Use Swagger, if enabled, to explore and test the API endpoints.

### 5. Run the Frontend

```bash
cd LifeLink.Client
npm install
npm run dev
```

Update the frontend API base URL if your local backend URL differs.

## Configuration and Secrets

Do not commit:
- Database credentials.
- JWT signing keys.
- SMTP credentials.
- API keys.
- Other sensitive configuration values.

Use:
- .NET User Secrets.
- Environment variables.
- Local untracked configuration files.

The included `appsettings.json` should contain placeholders or non-sensitive default settings only.

## Development Milestones

| Milestone | Description |
|---|---|
| v1.0 | Core authentication, donor management, blood requests, and donor discovery baseline |
| v1.1 | Rule-based chatbot integration |
| v1.2 | AI Blood Request Assistant using Ollama and Llama 3.2 |

## Planned Improvements

- RabbitMQ-based asynchronous inter-service messaging where needed.
- Further automated testing, including integration tests.
- Deployment and CI/CD pipeline.
- Production monitoring and logging improvements.
- Further performance and scalability improvements.
- Additional AI-assisted capabilities where they provide meaningful value.

## Project Status

LifeLink is actively developed as a learning and portfolio project. Development follows incremental milestones, with an emphasis on business requirements, Clean Architecture, secure API design, frontend/backend integration, testing, and practical AI integration.

## Disclaimer

LifeLink facilitates donor discovery and coordination. It is not a substitute for medical advice, blood-bank procedures, laboratory testing, or professional confirmation of donor-recipient compatibility.

AI-generated information may be incomplete or inaccurate. All extracted information must be reviewed by the requester before submission. Donor eligibility and medical compatibility must always be confirmed by qualified medical professionals.
