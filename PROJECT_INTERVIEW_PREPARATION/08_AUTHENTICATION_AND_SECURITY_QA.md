# AUTHENTICATION AND SECURITY

<a id="q08-1"></a>

## Q08-1

### Question

What makes a valid LifeLink session?

### Difficulty

Intermediate

### Concept

JWT bearer validation checks the issuer, audience, signature and expiry of a presented token.

### Detailed Answer

Login verifies the password and issues a signed token with identity and role claims. The API reads it from a Secure, HttpOnly cookie and checks validation settings. A valid session still needs permission for the target resource.

### Project Implementation

AuthController sets the cookie. JwtTokenService builds the token. Program.cs configures the bearer handler and role policies.

### Source Code Reference

[LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs#L37) · [LifeLink.Infrastructure/Security/JwtTokenService.cs](../LifeLink.Infrastructure/Security/JwtTokenService.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

A cookie helps keep the token out of browser JavaScript; the API can enforce role policies without a server session lookup for every action.

### Alternatives

Server-managed sessions can revoke centrally at the cost of session storage and lookup.

### Real-World Scenario

A signed token expires while a dashboard is open.

### Follow-up Questions

Does logout revoke all copies?

The endpoint clears the cookie. Server-side revocation is not evidenced.

### Interview-Ready Answer

Login issues a short-lived JWT cookie. The API validates it and independently checks role and ownership.

---

<a id="q08-2"></a>

## Q08-2

### Question

How is password reset designed to protect the recovery credential?

### Difficulty

Advanced

### Concept

Recovery tokens are time-limited capabilities and should be single use.

### Detailed Answer

The service generates a random token, stores a derived hash and expiration, and emails a URL carrying the original token. The database update matches the hash and expiry and clears recovery fields when changing the password.

### Project Implementation

AuthService.RequestPasswordResetAsync and ResetPasswordAsync use MailKit and AuthRepository.ExecuteUpdateAsync.

### Source Code Reference

[LifeLink.Application/Services/AuthService.cs](../LifeLink.Application/Services/AuthService.cs#L65) · [LifeLink.Infrastructure/Repositories/AuthRepository.cs](../LifeLink.Infrastructure/Repositories/AuthRepository.cs#L69) · [LifeLink.Infrastructure/Email/MailKitEmailService.cs](../LifeLink.Infrastructure/Email/MailKitEmailService.cs) · [LifeLink.Application/Options/PasswordResetOptions.cs](../LifeLink.Application/Options/PasswordResetOptions.cs)

### Why This Approach?

Atomic consumption prevents a completed reset from leaving the same recovery record valid.

### Alternatives

A separate token table supports multiple requests and revocation history with extra retention requirements.

### Real-World Scenario

Two reset submissions race on one token.

### Follow-up Questions

What is visible to the requester for unknown email?

The endpoint uses a generic outward response.

### Interview-Ready Answer

The email carries the raw reset token. Storage holds its hash, and the password update consumes it atomically.
