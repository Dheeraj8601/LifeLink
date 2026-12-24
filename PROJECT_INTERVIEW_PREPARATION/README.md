# LifeLink technical interview preparation

This pack follows LifeLink from the portfolio problem through the React client, ASP.NET Core use cases, SQL Server state, Ollama assistants, Hangfire jobs, testing and the documented Azure/Vercel release path. It is written for a full-stack developer with about 2.5 years of experience. Use the source references to inspect where each claim comes from.

## Study order

1. Read the [knowledge base](00_PROJECT_KNOWLEDGE_BASE.md) and practice a two-minute project explanation from [project overview](01_PROJECT_OVERVIEW_QA.md).
2. Study [business logic](03_BUSINESS_LOGIC_QA.md), [database and SQL](07_DATABASE_AND_SQL_QA.md), and [authentication and security](08_AUTHENTICATION_AND_SECURITY_QA.md). Be ready to trace request progress, donor locks, ownership checks and the JWT cookie.
3. Work through the frontend/backend, model extraction, donor-agent, jobs, and deployment files. Use the [code map](25_PROJECT_CODE_REFERENCE.md) to open implementation entry points and the [implementation matrix](26_IMPLEMENTED_VS_NOT_IMPLEMENTED.md) to check which branch contains each feature.
4. Use the [75 advanced cases](22_ADVANCED_PROJECT_SPECIFIC_QA.md) for concurrency, failure modes and trade-offs. The [question index](27_INTERVIEW_QUESTION_INDEX.md) groups all 117 canonical questions by interview round.
5. Simulate the [seven mock rounds](23_MOCK_INTERVIEWS.md). Answer aloud before reading the answer key, then explain the source path and take one follow-up. Start with the rounds most relevant to the job description.
6. Finish with [quick revision](24_QUICK_REVISION_NOTES.md). Use the [archive map](28_PREVIOUS_CODEX_DOCUMENTATION.md) to find the original resume audit material and measurements.

## Evidence conventions

Develop source is anchored at `09c5fd5`. The Azure/Vercel configuration is on the separate deployment ref at `68fbf55`. The pack names the ref when a file is available only there. Suggested designs have their own status. Hosted deployments, test pass rate, coverage and business outcomes require their own observations. Use Git attribution for personal claims only after confirming the identity and the changes you authored.

The mock round answer keys reference the canonical bank. Counts are 117 unique questions and detailed answers, including 75 advanced or expert cases in file 22. Follow-ups and question repeats in mock practice are excluded from those totals.
