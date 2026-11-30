# LifeLink — Emergency Blood Donor Connect

**LifeLink** is an emergency blood donor connection platform designed to bridge the gap between blood requesters and eligible blood donors. It enables users to find compatible donors, submit blood requests, manage donor responses, track donation fulfillment, and receive real-time notifications.

The platform is built using **ASP.NET Core 10 Web API, React, SQL Server, and Clean Architecture**, with a focus on maintainability, scalability, security, and real-world business workflows.

> **Current milestone:** v1.0 — Core Platform (Pre-AI Baseline)

---

## Table of Contents

- [Project Overview](#project-overview)
- [Technology Stack](#technology-stack)
- [Architecture](#architecture)
- [Implemented Features](#implemented-features)
- [Authentication and Security](#authentication-and-security)
- [Blood Request Workflow](#blood-request-workflow)
- [Donation Fulfillment Workflow](#donation-fulfillment-workflow)
- [Notifications](#notifications)
- [Caching and Health Monitoring](#caching-and-health-monitoring)
- [Testing](#testing)
- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
- [Current Development Status](#current-development-status)
- [Future Enhancements](#future-enhancements)

---

## Project Overview

In emergency situations, finding an eligible blood donor quickly can be challenging.

LifeLink provides a centralized platform where:

- Users can register and manage their accounts.
- Donors can create and maintain donor profiles.
- Requesters can create emergency blood requests.
- Eligible donors can respond to nearby blood requests.
- Requesters can accept or reject donor responses.
- Donation progress can be tracked until fulfillment.
- Users receive notifications about relevant activities.
- Administrators can manage donor verification and city information.

The application follows a structured backend architecture to keep business logic independent of API controllers and infrastructure concerns.

---

## Technology Stack

### Backend

- ASP.NET Core 10 Web API
- C#
- Entity Framework Core
- Clean Architecture
- Repository Pattern
- Unit of Work Pattern
- JWT Authentication
- ASP.NET Core Rate Limiting
- SignalR
- MailKit

### Frontend

- React.js
- JavaScript
- HTML5
- CSS3
- Vite

### Database

- Microsoft SQL Server
- Entity Framework Core Database First / Scaffolding
- Stored Procedures
- Database Constraints and Indexes

### Testing

- xUnit
- Moq
- Unit Testing

### Additional Technologies

- In-Memory Caching
- ASP.NET Core Health Checks
- Hangfire
- NetTopologySuite

---

## Architecture

LifeLink follows **Clean Architecture** with separate projects for API, Application, Domain, Infrastructure, and Tests.

```text
LifeLink
│
├── LifeLink.Api
│   ├── Controllers
│   ├── Middleware
│   ├── Hubs
│   ├── Health
│   └── Program.cs
│
├── LifeLink.Application
│   ├── DTOs
│   ├── Interfaces
│   │   ├── Repositories
│   │   ├── Services
│   │   └── Security
│   └── Services
│
├── LifeLink.Domain
│   ├── Entities
│   ├── Enums
│   └── Domain Logic
│
├── LifeLink.Infrastructure
│   ├── Data
│   ├── Repositories
│   ├── Security
│   └── External Services
│
├── LifeLink.Tests
│   └── Services
│
└── LifeLink.Client
    ├── src
    │   ├── components
    │   ├── pages
    │   ├── services
    │   └── context
    └── package.json
```

### Architectural Flow

```text
React Frontend
      |
      v
ASP.NET Core API
      |
      v
Application Layer
      |
      v
Domain Layer
      |
      v
Infrastructure Layer
      |
      v
SQL Server
```

The Application layer contains business use cases and interfaces, while Infrastructure provides implementations for database access and external integrations.

---

## Implemented Features

### 1. Authentication and User Management

- User registration and login.
- JWT-based authentication.
- HttpOnly authentication cookie.
- Role-based authorization.
- Password hashing.
- Forgot password functionality.
- Secure password reset using time-limited tokens.
- Password reset token hashing and invalidation.

### 2. Donor Management

- Donor profile registration.
- Blood group management.
- City association.
- Donor availability management.
- Donor verification workflow.
- Donor eligibility validation.
- Last donation date tracking.
- Location information using latitude and longitude.
- Blood group compatibility validation.

### 3. Blood Request Management

- Create emergency blood requests.
- Specify blood group, hospital, units required, and urgency.
- Track request status.
- View available blood requests.
- Submit donor responses.
- Accept or reject donor responses.
- Prevent duplicate donor responses.
- Validate donor eligibility and blood compatibility.
- Expiration handling for blood requests.
- Request cancellation workflow.

### 4. Donation Fulfillment

- Track accepted donor commitments separately from completed donations.
- Record donation confirmations.
- Track fulfilled units.
- Support partially fulfilled requests.
- Automatically update fulfillment status based on confirmed donations.
- Handle cancellation and withdrawal workflows.
- Prevent invalid donation state transitions.

### 5. Admin Management

- View pending donor verification requests.
- Verify donor profiles.
- Reject donor verification requests.
- Manage city information.
- Access administrative dashboard statistics.

### 6. Notification System

- Real-time notifications using SignalR.
- Notification management.
- Read and unread notification tracking.
- Notifications for blood request responses.
- Notifications for response status changes.
- Notifications related to request cancellation and donation workflows.

### 7. Email Integration

- Email delivery using MailKit.
- Password reset emails.
- SMTP configuration through application settings and User Secrets.

### 8. API Performance and Reliability

- In-memory caching for frequently accessed city data.
- In-memory caching for donor-related data.
- Cache invalidation when relevant data changes.
- API rate limiting.
- Application liveness health check.
- SQL Server connectivity health check.

Health endpoints:

| Endpoint | Purpose |
|---|---|
| `/health` | Overall application and dependency health |
| `/health/live` | Application liveness |

---

## Authentication and Security

LifeLink includes several security mechanisms:

- JWT-based authentication.
- HttpOnly authentication cookies.
- Password hashing.
- Secure password reset tokens.
- Role-based access control.
- Input validation.
- API rate limiting.
- Donor eligibility and commitment validation.

Sensitive configuration such as database credentials and SMTP credentials should be stored outside source control using User Secrets or environment variables.

---

## Blood Request Workflow

```text
Requester Creates Blood Request
             |
             v
       Request Status: Open
             |
             v
       Eligible Donors
        Submit Responses
             |
             v
      Requester Reviews
        Donor Responses
             |
       +-----+-----+
       |           |
       v           v
    Accept       Reject
       |
       v
 Donor Commitment
       |
       v
 Donation Takes Place
       |
       v
 Requester Confirms Donation
       |
       v
 Fulfillment Progress Updated
       |
       +----------------------+
       |                      |
       v                      v
 Partially Fulfilled       Fulfilled
```

**Important business rule:** An accepted donor response represents a commitment to donate. It does not mean that the donation has already taken place. Fulfillment is updated through the donation confirmation workflow.

---

## Donation Fulfillment Workflow

LifeLink distinguishes between:

- Pending donor responses.
- Accepted donor commitments.
- Confirmed donations.
- Withdrawn or cancelled donations.

This separation ensures that the platform does not incorrectly mark a blood request as fulfilled simply because enough donors have accepted it.

The request is fulfilled only when the required donation units have been confirmed.

---

## Notifications

SignalR is used to deliver real-time notifications to connected users.

Examples include:

- New donor response.
- Donor response accepted.
- Donor response rejected.
- Blood request cancellation.
- Donation workflow updates.

The frontend manages notification state and read/unread status.

---

## Caching and Health Monitoring

### Caching

In-memory caching reduces repeated database access for frequently requested data.

Implemented caching includes:

- City information.
- Donor-related data.
- Cache invalidation when relevant data changes.

### Health Monitoring

Health checks monitor:

- Application liveness.
- SQL Server connectivity.

These endpoints provide a foundation for deployment monitoring and future infrastructure improvements.

---

## Testing

The backend includes unit tests using:

- xUnit
- Moq

The test suite covers service-level business logic, including:

- Donor registration and eligibility.
- Blood request operations.
- Donor responses.
- Response status transitions.
- Business validation.
- Fulfillment-related behavior.

**Latest verified test result for this milestone:**

| Metric | Result |
|---|---:|
| Total Tests | 141 |
| Passed | 141 |
| Failed | 0 |
| Skipped | 0 |

Run tests:

```bash
dotnet test LifeLink.Tests/LifeLink.Tests.csproj
```

Build the solution:

```bash
dotnet build LifeLink.slnx
```

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- Microsoft SQL Server
- SQL Server Management Studio
- Node.js
- npm
- Visual Studio 2022 or a compatible IDE supporting .NET 10

### 1. Clone the Repository

```bash
git clone https://github.com/Dheeraj8601/LifeLink.git
cd LifeLink
```

### 2. Configure the Database

Create a SQL Server database and configure the connection string using User Secrets or environment variables.

Example connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=LifeLinkDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Use the actual connection string expected by the API configuration.

### 3. Configure Application Secrets

Configure the required JWT, SMTP, and other application settings through User Secrets or environment variables.

Do not commit production credentials to GitHub.

### 4. Run the Backend

```bash
dotnet restore
dotnet build LifeLink.slnx
dotnet run --project LifeLink.Api
```

### 5. Run the Frontend

Navigate to the React client directory:

```bash
cd LifeLink.Client
npm install
npm run dev
```

Open the local development URL displayed by Vite.

---

## Current Development Status

**Milestone: v1.0 — Core Platform (Pre-AI Baseline)**

Completed:

- Clean Architecture backend.
- React frontend.
- Authentication and authorization.
- Donor management.
- Blood request management.
- Donor response workflows.
- Donation fulfillment and cancellation workflows.
- Admin donor verification and city management.
- Real-time notifications.
- Email integration.
- API rate limiting.
- In-memory caching.
- Health checks.
- 141 passing unit tests.

This milestone represents the platform before the next phase of AI-related development.

---

## Future Enhancements

Planned for subsequent development milestones:

- AI-powered donor matching and recommendations.
- Intelligent blood demand prediction.
- AI-assisted emergency request prioritization.
- Smart donor availability recommendations.
- AI-powered insights and analytics.

These are planned enhancements and are not part of the current v1.0 baseline.

---

## Author

**Dheeraj S**

Associate Software Engineer | Full Stack Developer

GitHub: [Dheeraj8601](https://github.com/Dheeraj8601)

---

## License

This project is currently maintained as a development project. Add an appropriate open-source license before permitting external reuse.
