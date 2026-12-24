# Interview question index

117 unique primary questions and detailed answers. The 42 topic questions are in files 01–21. The 75 advanced cases are in file 22. The mock rounds reference the same canonical prompts and carry answer keys so the round structure adds practice without inflating the unique count.

## Round 1 – Project introduction and problem statement

- [Q01-1](01_PROJECT_OVERVIEW_QA.md#q01-1) What is LifeLink and how would you introduce it? — Beginner
- [Q01-2](01_PROJECT_OVERVIEW_QA.md#q01-2) What evidence supports calling this a full-stack project? — Beginner
- [Q02-1](02_PROBLEM_STATEMENT_AND_REQUIREMENTS_QA.md#q02-1) What problem is the request and donor coordination workflow intended to solve? — Beginner
- [Q02-2](02_PROBLEM_STATEMENT_AND_REQUIREMENTS_QA.md#q02-2) Which non-functional requirements can you substantiate? — Intermediate
- [Q03-1](03_BUSINESS_LOGIC_QA.md#q03-1) Why are responses and donations separate entities? — Advanced
- [Q03-2](03_BUSINESS_LOGIC_QA.md#q03-2) How do request expiration and reopening interact? — Advanced
- [Q21-1](21_ARCHITECTURAL_TRADEOFFS_QA.md#q21-1) Why is a modular monolith a practical fit today? — Intermediate
- [A01](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a01) What lifecycle would you show to demonstrate value without implying a medical eligibility check? — Advanced
- [A02](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a02) Which facts support an honest outcome statement for the resume? — Advanced
- [A03](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a03) What distinguishes public sign-up from admin approval in the product model? — Advanced
- [A04](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a04) Why is urgency stored independently of request status? — Advanced
- [A05](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a05) How should an interviewer distinguish a requester role from resource ownership? — Advanced
- [A06](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a06) Why model an invitation separately from a response? — Advanced
- [A07](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a07) What happens to remaining units when a donation is disputed? — Advanced
- [A08](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a08) Why could reopening a request need to re-evaluate prior progress? — Advanced

## Round 2 – Frontend and backend engineering

- [Q05-1](05_FRONTEND_ENGINEERING_QA.md#q05-1) How do authentication state and routing interact in React? — Intermediate
- [Q05-2](05_FRONTEND_ENGINEERING_QA.md#q05-2) How do live events influence the dashboard UI? — Advanced
- [Q06-1](06_BACKEND_ENGINEERING_QA.md#q06-1) How does a request move through the ASP.NET Core API? — Intermediate
- [Q06-2](06_BACKEND_ENGINEERING_QA.md#q06-2) Why is validation split between transport and application layers? — Advanced
- [Q09-1](09_API_AND_INTEGRATION_QA.md#q09-1) Why do several list endpoints return pagination metadata? — Intermediate
- [Q09-2](09_API_AND_INTEGRATION_QA.md#q09-2) Which external calls are part of the request path? — Intermediate
- [A09](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a09) How does an Axios interceptor centralize session expiry handling? — Advanced
- [A10](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a10) When can route guards alone create a false sense of security? — Advanced
- [A11](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a11) Why keep the donor list and nearby donor domain behavior out of React? — Advanced
- [A12](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a12) What happens when a list refresh and a live notification arrive together? — Advanced
- [A13](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a13) Why can the frontend bundle succeed while ESLint fails? — Advanced
- [A14](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a14) Why would you consider request cancellation for competing client searches? — Advanced
- [A15](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a15) How would you decompose the dashboard without breaking existing flows? — Advanced
- [A16](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a16) What does it mean to use JavaScript date values for time-sensitive request UI? — Advanced
- [A17](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a17) Why should an endpoint return 409 for some business-rule failures? — Advanced

## Round 3 – Database, APIs and security

- [Q07-1](07_DATABASE_AND_SQL_QA.md#q07-1) How is the database organized around donors and requests? — Intermediate
- [Q07-2](07_DATABASE_AND_SQL_QA.md#q07-2) What does the nearby donor query push down to SQL Server? — Advanced
- [Q08-1](08_AUTHENTICATION_AND_SECURITY_QA.md#q08-1) What makes a valid LifeLink session? — Intermediate
- [Q08-2](08_AUTHENTICATION_AND_SECURITY_QA.md#q08-2) How is password reset designed to protect the recovery credential? — Advanced
- [A18](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a18) How are repeated registration attempts handled across concurrent requests? — Advanced
- [A19](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a19) How do lock hints help enforce the cross-request donor commitment rule? — Expert
- [A20](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a20) What does a unique request and donor pair protect, and where does it stop? — Advanced
- [A21](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a21) How does parameter binding protect lock queries and stored procedure calls? — Advanced
- [A22](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a22) How would you reason about paging consistency during concurrent updates? — Advanced
- [A23](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a23) What does JWT lifetime validation mean during incidents involving stale roles? — Advanced
- [A24](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a24) What is the difference between CORS and request-origin protection here? — Expert
- [A25](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a25) What privacy requirement does the public donor lookup raise? — Advanced
- [A26](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a26) Why might per-IP throttling need reverse-proxy review? — Advanced
- [A27](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a27) Why can DateOnly be appropriate for donor cooldown persistence? — Advanced
- [A28](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a28) How do you stop an admin query from returning unnecessary donor fields? — Advanced
- [A29](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a29) How do you protect a password reset against overlapping consumption attempts? — Expert
- [A30](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a30) Why should a SQL schema review include handwritten procedures and Hangfire objects? — Advanced

## Round 4 – Architecture and system design

- [Q04-1](04_ARCHITECTURE_AND_DESIGN_QA.md#q04-1) How does dependency inversion appear in LifeLink? — Intermediate
- [Q04-2](04_ARCHITECTURE_AND_DESIGN_QA.md#q04-2) How do the repository and unit-of-work patterns cooperate? — Advanced
- [Q13-1](13_BACKGROUND_JOBS_AND_ASYNCHRONOUS_PROCESSING_QA.md#q13-1) What runs synchronously and what runs in Hangfire? — Intermediate
- [Q13-2](13_BACKGROUND_JOBS_AND_ASYNCHRONOUS_PROCESSING_QA.md#q13-2) Where can failures occur between persisted state and notification delivery? — Advanced
- [Q18-1](18_PERFORMANCE_AND_SCALABILITY_QA.md#q18-1) Which performance techniques are implemented and which results are measured? — Intermediate
- [Q18-2](18_PERFORMANCE_AND_SCALABILITY_QA.md#q18-2) What changes when you scale the API to multiple replicas? — Advanced
- [Q21-2](21_ARCHITECTURAL_TRADEOFFS_QA.md#q21-2) Which future enhancement has the strongest source-based case? — Advanced
- [A31](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a31) Why is the transaction opened in an application orchestration path? — Advanced
- [A32](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a32) How would you inspect potential deadlocks between invitation and response operations? — Expert
- [A33](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a33) Which responsibilities sit in domain models versus services? — Advanced
- [A34](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a34) What role do domain-to-persistence mappers play? — Advanced
- [A35](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a35) Why is one model adapter contract per AI workflow useful? — Advanced
- [A36](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a36) When would an outbox be preferable to directly enqueueing Hangfire jobs? — Expert
- [A37](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a37) When would you extract Hangfire into a separate process? — Advanced
- [A38](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a38) Why is net new service decomposition not the first scaling change here? — Advanced
- [A39](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a39) How should readiness reflect startup ordering and dependencies? — Advanced

## Round 5 – AI, LLMs and AI agents

- [Q10-1](10_AI_AND_LLM_QA.md#q10-1) What does Ollama do when a requester describes a need? — Intermediate
- [Q10-2](10_AI_AND_LLM_QA.md#q10-2) How would you evaluate the model integration? — Advanced
- [Q11-1](11_AI_AGENTS_QA.md#q11-1) What makes the donor assistant a bounded agent workflow? — Advanced
- [Q11-2](11_AI_AGENTS_QA.md#q11-2) How would you explain the difference between the FAQ and donor agent? — Intermediate
- [Q12-1](12_RAG_AND_VECTOR_DATABASE_QA.md#q12-1) Does LifeLink implement retrieval-augmented generation? — Intermediate
- [Q12-2](12_RAG_AND_VECTOR_DATABASE_QA.md#q12-2) How would you add a policy knowledge base without exposing donor data? — Advanced
- [A40](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a40) What actually bounds a donor agent request? — Advanced
- [A41](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a41) How does the agent prevent answering some personal questions without data? — Advanced
- [A42](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a42) Why does the model lack authority to supply the donor ID? — Expert
- [A43](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a43) How should malformed structured extraction be handled? — Advanced
- [A44](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a44) What configuration evidence proves Ollama is integrated without proving a hosted model exists? — Advanced
- [A45](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a45) What risks remain after validating tool names and limiting agent steps? — Expert
- [A46](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a46) How does request-scoped conversation state affect model behavior? — Advanced
- [A47](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a47) When would a deterministic workflow assistant be preferable to an LLM? — Advanced
- [A48](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a48) How would you add a model timeout and user-facing fallback without breaking donor actions? — Expert
- [A49](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a49) Why would an AI feature need explicit data retention decisions despite local hosting? — Advanced

## Round 6 – Testing, DevOps and deployment

- [Q14-1](14_TESTING_AND_QUALITY_ASSURANCE_QA.md#q14-1) What is the test portfolio’s proven scope? — Intermediate
- [Q14-2](14_TESTING_AND_QUALITY_ASSURANCE_QA.md#q14-2) Why is SQLite useful for reviewed donors and insufficient for spatial locking cases? — Advanced
- [Q15-1](15_GIT_AND_VERSION_CONTROL_QA.md#q15-1) What does the Git graph show about development and release history? — Intermediate
- [Q15-2](15_GIT_AND_VERSION_CONTROL_QA.md#q15-2) How would you prevent a documentation-only branch from staging unrelated work? — Advanced
- [Q16-1](16_DEVOPS_AND_CICD_QA.md#q16-1) What does the deployment workflow actually automate? — Intermediate
- [Q16-2](16_DEVOPS_AND_CICD_QA.md#q16-2) What gate would most improve release confidence? — Advanced
- [Q17-1](17_CLOUD_AND_DEPLOYMENT_QA.md#q17-1) How is the application wired for Azure and Vercel? — Intermediate
- [Q17-2](17_CLOUD_AND_DEPLOYMENT_QA.md#q17-2) Why is setting up Azure SQL separate from deploying the API artifact? — Advanced
- [A50](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a50) How would you design a test that actually exercises the donor lock? — Expert
- [A51](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a51) Why does an explicit SQLite test identity help check the reviewed-donor contract? — Advanced
- [A52](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a52) How do you trace which code a deployment workflow is capable of shipping? — Advanced
- [A53](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a53) Which evidence would prove the same-origin deployment fix worked? — Advanced
- [A54](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a54) How would you release a schema change alongside a new backend feature? — Expert
- [A55](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a55) Why is the current release authentication mechanism worth reviewing? — Advanced
- [A56](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a56) How would you reproduce the prior audit's test results responsibly? — Advanced
- [A57](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a57) What is the minimal useful smoke test sequence for this deployment? — Advanced
- [A58](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a58) How can a Git-based release process lose a reviewed feature despite successful CI? — Advanced
- [A59](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a59) What does the absence of Docker or IaC imply for reproducibility? — Advanced

## Round 7 – Advanced production troubleshooting

- [Q19-1](19_LOGGING_AND_MONITORING_QA.md#q19-1) What can the liveness and readiness routes actually tell you? — Intermediate
- [Q19-2](19_LOGGING_AND_MONITORING_QA.md#q19-2) What operational logging is present and what evidence is missing? — Advanced
- [Q20-1](20_TROUBLESHOOTING_AND_PRODUCTION_SCENARIOS_QA.md#q20-1) How would you investigate login success followed by a dashboard 401? — Advanced
- [Q20-2](20_TROUBLESHOOTING_AND_PRODUCTION_SCENARIOS_QA.md#q20-2) How would you debug an incorrect request fulfillment count? — Advanced
- [A60](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a60) How would you diagnose missing notifications when the request row exists? — Advanced
- [A61](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a61) What is the difference between a failing job and a failing recipient notification? — Advanced
- [A62](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a62) What happens if an expiry reminder is marked sent before delivery fails? — Expert
- [A63](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a63) How would you tell a spatial query regression from a data eligibility change? — Advanced
- [A64](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a64) How could per-result confirmation counts affect a large open-request page? — Expert
- [A65](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a65) How do you diagnose repeated 429 responses behind a proxy? — Advanced
- [A66](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a66) How would you respond to slow Ollama calls during a dashboard incident? — Advanced
- [A67](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a67) How would you diagnose SQL health passing but admin operations failing? — Advanced
- [A68](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a68) How should a rollback plan account for database and background-job changes? — Expert
- [A69](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a69) What would you measure before moving to a distributed cache and SignalR service? — Advanced
- [A70](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a70) What logs should be retained when debugging an authenticated browser issue? — Expert
- [A71](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a71) How would you prioritize three concurrent incidents in this app? — Expert
- [A72](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a72) How can pending or disputed donations skew a business KPI if modelled incorrectly? — Advanced
- [A73](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a73) How should UTC and local time be handled in incident correlation? — Advanced
- [A74](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a74) How would you trace overlapping job execution after a redeploy? — Expert
- [A75](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a75) What first measurements would support an availability claim after deployment? — Advanced
