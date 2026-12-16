/*
    LifeLinkDb - Azure SQL Database schema deployment
    Source: SSMS schema-only export supplied by the project owner (16-Dec-2026).

    IMPORTANT:
    - Connect SSMS to the TARGET EMPTY Azure SQL Database before executing.
    - Do not run this script against the existing local LifeLinkDb.
    - This script creates schema objects only; it does not copy application rows,
      city seed data, admin users, Hangfire job history, or other persisted data.
    - Database-level settings, CREATE DATABASE/file paths, USE statements, and
      SQL Server filegroup placement clauses were excluded for Azure SQL Database.
    - HangFire schema/tables, indexes, foreign keys, check constraints, defaults,
      stored procedures, and the donor geography spatial index are retained.
*/
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE SCHEMA [HangFire]
GO
/****** Object:  Table [dbo].[AIInteractionLogs]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AIInteractionLogs](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[FeatureName] [nvarchar](100) NOT NULL,
	[ModelName] [nvarchar](100) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[DurationMs] [int] NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[BloodRequests]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BloodRequests](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RequesterId] [int] NOT NULL,
	[CityId] [int] NOT NULL,
	[BloodGroup] [varchar](3) NOT NULL,
	[HospitalName] [nvarchar](200) NOT NULL,
	[HospitalAddress] [nvarchar](500) NOT NULL,
	[Latitude] [decimal](9, 6) NULL,
	[Longitude] [decimal](9, 6) NULL,
	[UnitsRequired] [int] NOT NULL,
	[Urgency] [nvarchar](20) NOT NULL,
	[Description] [nvarchar](1000) NULL,
	[Status] [nvarchar](30) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[Location] [geography] NULL,
	[ExpiresAt] [datetime2](7) NOT NULL,
	[ReopenedAt] [datetime2](7) NULL,
	[ReopenCount] [int] NOT NULL,
	[ExpirationReminderSentAt] [datetime2](7) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[Cities]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Cities](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[State] [nvarchar](100) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_Cities_Name_State] UNIQUE NONCLUSTERED 
(
	[Name] ASC,
	[State] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[Donations]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Donations](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[BloodRequestId] [int] NOT NULL,
	[DonorProfileId] [int] NOT NULL,
	[Status] [varchar](40) NOT NULL,
	[DonorConfirmedAt] [datetime2](7) NOT NULL,
	[RequesterConfirmedAt] [datetime2](7) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_Donations] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_Donations_BloodRequest_Donor] UNIQUE NONCLUSTERED 
(
	[BloodRequestId] ASC,
	[DonorProfileId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[DonorInvitations]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DonorInvitations](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[BloodRequestId] [int] NOT NULL,
	[DonorProfileId] [int] NOT NULL,
	[Status] [varchar](20) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[RespondedAt] [datetime2](7) NULL,
	[CancelledAt] [datetime2](7) NULL,
 CONSTRAINT [PK_DonorInvitations] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_DonorInvitations_Request_Donor] UNIQUE NONCLUSTERED 
(
	[BloodRequestId] ASC,
	[DonorProfileId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[DonorProfiles]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DonorProfiles](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[CityId] [int] NOT NULL,
	[BloodGroup] [varchar](3) NOT NULL,
	[Latitude] [decimal](9, 6) NULL,
	[Longitude] [decimal](9, 6) NULL,
	[IsAvailable] [bit] NOT NULL,
	[IsVerified] [bit] NOT NULL,
	[LastDonationDate] [date] NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[Location] [geography] NULL,
	[VerificationStatus] [nvarchar](20) NOT NULL,
	[RejectionReason] [nvarchar](500) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_DonorProfiles_UserId] UNIQUE NONCLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[Notifications]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Notifications](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[BloodRequestId] [int] NULL,
	[Title] [nvarchar](200) NOT NULL,
	[Message] [nvarchar](1000) NOT NULL,
	[IsRead] [bit] NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[NotificationType] [nvarchar](50) NOT NULL,
	[ResponseId] [int] NULL,
	[PayloadJson] [nvarchar](max) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[RequestResponses]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RequestResponses](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[BloodRequestId] [int] NOT NULL,
	[DonorId] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[RespondedAt] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_RequestResponses_Request_Donor] UNIQUE NONCLUSTERED 
(
	[BloodRequestId] ASC,
	[DonorId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [dbo].[Users]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Users](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[FullName] [nvarchar](150) NOT NULL,
	[Email] [nvarchar](256) NOT NULL,
	[PasswordHash] [nvarchar](500) NOT NULL,
	[PhoneNumber] [nvarchar](20) NOT NULL,
	[Role] [nvarchar](20) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[PasswordResetTokenHash] [varchar](64) NULL,
	[PasswordResetTokenExpiresAt] [datetime2](7) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[AggregatedCounter]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[AggregatedCounter](
	[Key] [nvarchar](100) NOT NULL,
	[Value] [bigint] NOT NULL,
	[ExpireAt] [datetime] NULL,
 CONSTRAINT [PK_HangFire_CounterAggregated] PRIMARY KEY CLUSTERED 
(
	[Key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Counter]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Counter](
	[Key] [nvarchar](100) NOT NULL,
	[Value] [int] NOT NULL,
	[ExpireAt] [datetime] NULL,
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
 CONSTRAINT [PK_HangFire_Counter] PRIMARY KEY CLUSTERED 
(
	[Key] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Hash]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Hash](
	[Key] [nvarchar](100) NOT NULL,
	[Field] [nvarchar](100) NOT NULL,
	[Value] [nvarchar](max) NULL,
	[ExpireAt] [datetime2](7) NULL,
 CONSTRAINT [PK_HangFire_Hash] PRIMARY KEY CLUSTERED 
(
	[Key] ASC,
	[Field] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = ON, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Job]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Job](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[StateId] [bigint] NULL,
	[StateName] [nvarchar](20) NULL,
	[InvocationData] [nvarchar](max) NOT NULL,
	[Arguments] [nvarchar](max) NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[ExpireAt] [datetime] NULL,
 CONSTRAINT [PK_HangFire_Job] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[JobParameter]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[JobParameter](
	[JobId] [bigint] NOT NULL,
	[Name] [nvarchar](40) NOT NULL,
	[Value] [nvarchar](max) NULL,
 CONSTRAINT [PK_HangFire_JobParameter] PRIMARY KEY CLUSTERED 
(
	[JobId] ASC,
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[JobQueue]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[JobQueue](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[JobId] [bigint] NOT NULL,
	[Queue] [nvarchar](50) NOT NULL,
	[FetchedAt] [datetime] NULL,
 CONSTRAINT [PK_HangFire_JobQueue] PRIMARY KEY CLUSTERED 
(
	[Queue] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[List]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[List](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[Key] [nvarchar](100) NOT NULL,
	[Value] [nvarchar](max) NULL,
	[ExpireAt] [datetime] NULL,
 CONSTRAINT [PK_HangFire_List] PRIMARY KEY CLUSTERED 
(
	[Key] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Schema]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Schema](
	[Version] [int] NOT NULL,
 CONSTRAINT [PK_HangFire_Schema] PRIMARY KEY CLUSTERED 
(
	[Version] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Server]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Server](
	[Id] [nvarchar](200) NOT NULL,
	[Data] [nvarchar](max) NULL,
	[LastHeartbeat] [datetime] NOT NULL,
 CONSTRAINT [PK_HangFire_Server] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[Set]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[Set](
	[Key] [nvarchar](100) NOT NULL,
	[Score] [float] NOT NULL,
	[Value] [nvarchar](256) NOT NULL,
	[ExpireAt] [datetime] NULL,
 CONSTRAINT [PK_HangFire_Set] PRIMARY KEY CLUSTERED 
(
	[Key] ASC,
	[Value] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = ON, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Table [HangFire].[State]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [HangFire].[State](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[JobId] [bigint] NOT NULL,
	[Name] [nvarchar](20) NOT NULL,
	[Reason] [nvarchar](100) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[Data] [nvarchar](max) NULL,
 CONSTRAINT [PK_HangFire_State] PRIMARY KEY CLUSTERED 
(
	[JobId] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)
GO
/****** Object:  Index [IX_AIInteractionLogs_UserId_CreatedAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_AIInteractionLogs_UserId_CreatedAt] ON [dbo].[AIInteractionLogs]
(
	[UserId] ASC,
	[CreatedAt] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_BloodRequests_Status_City]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_BloodRequests_Status_City] ON [dbo].[BloodRequests]
(
	[Status] ASC,
	[CityId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_BloodRequests_Status_ExpiresAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_BloodRequests_Status_ExpiresAt] ON [dbo].[BloodRequests]
(
	[Status] ASC,
	[ExpiresAt] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Donations_BloodRequestId_Status]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_Donations_BloodRequestId_Status] ON [dbo].[Donations]
(
	[BloodRequestId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Donations_DonorProfileId_Status]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_Donations_DonorProfileId_Status] ON [dbo].[Donations]
(
	[DonorProfileId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_DonorInvitations_BloodRequestId_Status]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_DonorInvitations_BloodRequestId_Status] ON [dbo].[DonorInvitations]
(
	[BloodRequestId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_DonorInvitations_DonorProfileId_Status]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_DonorInvitations_DonorProfileId_Status] ON [dbo].[DonorInvitations]
(
	[DonorProfileId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_DonorProfiles_BloodGroup_City_Availability]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_DonorProfiles_BloodGroup_City_Availability] ON [dbo].[DonorProfiles]
(
	[BloodGroup] ASC,
	[CityId] ASC,
	[IsAvailable] ASC,
	[IsVerified] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_Notifications_UserId_IsRead]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_Notifications_UserId_IsRead] ON [dbo].[Notifications]
(
	[UserId] ASC,
	[IsRead] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_RequestResponses_BloodRequestId]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_RequestResponses_BloodRequestId] ON [dbo].[RequestResponses]
(
	[BloodRequestId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Users_PasswordResetTokenHash]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_Users_PasswordResetTokenHash] ON [dbo].[Users]
(
	[PasswordResetTokenHash] ASC
)
WHERE ([PasswordResetTokenHash] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_AggregatedCounter_ExpireAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_AggregatedCounter_ExpireAt] ON [HangFire].[AggregatedCounter]
(
	[ExpireAt] ASC
)
WHERE ([ExpireAt] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_Hash_ExpireAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Hash_ExpireAt] ON [HangFire].[Hash]
(
	[ExpireAt] ASC
)
WHERE ([ExpireAt] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_Job_ExpireAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Job_ExpireAt] ON [HangFire].[Job]
(
	[ExpireAt] ASC
)
INCLUDE([StateName]) 
WHERE ([ExpireAt] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HangFire_Job_StateName]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Job_StateName] ON [HangFire].[Job]
(
	[StateName] ASC
)
WHERE ([StateName] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_List_ExpireAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_List_ExpireAt] ON [HangFire].[List]
(
	[ExpireAt] ASC
)
WHERE ([ExpireAt] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_Server_LastHeartbeat]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Server_LastHeartbeat] ON [HangFire].[Server]
(
	[LastHeartbeat] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_Set_ExpireAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Set_ExpireAt] ON [HangFire].[Set]
(
	[ExpireAt] ASC
)
WHERE ([ExpireAt] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HangFire_Set_Score]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_Set_Score] ON [HangFire].[Set]
(
	[Key] ASC,
	[Score] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
/****** Object:  Index [IX_HangFire_State_CreatedAt]    Script Date: 16-12-2026 10:02:19 ******/
CREATE NONCLUSTERED INDEX [IX_HangFire_State_CreatedAt] ON [HangFire].[State]
(
	[CreatedAt] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
GO
ALTER TABLE [dbo].[AIInteractionLogs] ADD  CONSTRAINT [DF_AIInteractionLogs_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[BloodRequests] ADD  CONSTRAINT [DF_BloodRequests_Status]  DEFAULT ('Open') FOR [Status]
GO
ALTER TABLE [dbo].[BloodRequests] ADD  CONSTRAINT [DF_BloodRequests_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[BloodRequests] ADD  CONSTRAINT [DF_BloodRequests_ReopenCount]  DEFAULT ((0)) FOR [ReopenCount]
GO
ALTER TABLE [dbo].[Donations] ADD  CONSTRAINT [DF_Donations_Status]  DEFAULT ('PendingRequesterConfirmation') FOR [Status]
GO
ALTER TABLE [dbo].[Donations] ADD  CONSTRAINT [DF_Donations_DonorConfirmedAt]  DEFAULT (sysutcdatetime()) FOR [DonorConfirmedAt]
GO
ALTER TABLE [dbo].[Donations] ADD  CONSTRAINT [DF_Donations_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[DonorInvitations] ADD  CONSTRAINT [DF_DonorInvitations_Status]  DEFAULT ('Pending') FOR [Status]
GO
ALTER TABLE [dbo].[DonorInvitations] ADD  CONSTRAINT [DF_DonorInvitations_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[DonorProfiles] ADD  CONSTRAINT [DF_DonorProfiles_IsAvailable]  DEFAULT ((1)) FOR [IsAvailable]
GO
ALTER TABLE [dbo].[DonorProfiles] ADD  CONSTRAINT [DF_DonorProfiles_IsVerified]  DEFAULT ((0)) FOR [IsVerified]
GO
ALTER TABLE [dbo].[DonorProfiles] ADD  CONSTRAINT [DF_DonorProfiles_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[DonorProfiles] ADD  CONSTRAINT [DF_DonorProfiles_VerificationStatus]  DEFAULT ('Pending') FOR [VerificationStatus]
GO
ALTER TABLE [dbo].[Notifications] ADD  CONSTRAINT [DF_Notifications_IsRead]  DEFAULT ((0)) FOR [IsRead]
GO
ALTER TABLE [dbo].[Notifications] ADD  CONSTRAINT [DF_Notifications_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Notifications] ADD  CONSTRAINT [DF_Notifications_NotificationType]  DEFAULT ('General') FOR [NotificationType]
GO
ALTER TABLE [dbo].[RequestResponses] ADD  CONSTRAINT [DF_RequestResponses_Status]  DEFAULT ('Pending') FOR [Status]
GO
ALTER TABLE [dbo].[RequestResponses] ADD  CONSTRAINT [DF_RequestResponses_RespondedAt]  DEFAULT (sysutcdatetime()) FOR [RespondedAt]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[AIInteractionLogs]  WITH CHECK ADD  CONSTRAINT [FK_AIInteractionLogs_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
GO
ALTER TABLE [dbo].[AIInteractionLogs] CHECK CONSTRAINT [FK_AIInteractionLogs_Users]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [FK_BloodRequests_Cities] FOREIGN KEY([CityId])
REFERENCES [dbo].[Cities] ([Id])
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [FK_BloodRequests_Cities]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [FK_BloodRequests_Users] FOREIGN KEY([RequesterId])
REFERENCES [dbo].[Users] ([Id])
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [FK_BloodRequests_Users]
GO
ALTER TABLE [dbo].[Donations]  WITH CHECK ADD  CONSTRAINT [FK_Donations_BloodRequests] FOREIGN KEY([BloodRequestId])
REFERENCES [dbo].[BloodRequests] ([Id])
GO
ALTER TABLE [dbo].[Donations] CHECK CONSTRAINT [FK_Donations_BloodRequests]
GO
ALTER TABLE [dbo].[Donations]  WITH CHECK ADD  CONSTRAINT [FK_Donations_DonorProfiles] FOREIGN KEY([DonorProfileId])
REFERENCES [dbo].[DonorProfiles] ([Id])
GO
ALTER TABLE [dbo].[Donations] CHECK CONSTRAINT [FK_Donations_DonorProfiles]
GO
ALTER TABLE [dbo].[DonorInvitations]  WITH CHECK ADD  CONSTRAINT [FK_DonorInvitations_BloodRequests] FOREIGN KEY([BloodRequestId])
REFERENCES [dbo].[BloodRequests] ([Id])
GO
ALTER TABLE [dbo].[DonorInvitations] CHECK CONSTRAINT [FK_DonorInvitations_BloodRequests]
GO
ALTER TABLE [dbo].[DonorInvitations]  WITH CHECK ADD  CONSTRAINT [FK_DonorInvitations_DonorProfiles] FOREIGN KEY([DonorProfileId])
REFERENCES [dbo].[DonorProfiles] ([Id])
GO
ALTER TABLE [dbo].[DonorInvitations] CHECK CONSTRAINT [FK_DonorInvitations_DonorProfiles]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [FK_DonorProfiles_Cities] FOREIGN KEY([CityId])
REFERENCES [dbo].[Cities] ([Id])
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [FK_DonorProfiles_Cities]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [FK_DonorProfiles_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [FK_DonorProfiles_Users]
GO
ALTER TABLE [dbo].[Notifications]  WITH CHECK ADD  CONSTRAINT [FK_Notifications_BloodRequests] FOREIGN KEY([BloodRequestId])
REFERENCES [dbo].[BloodRequests] ([Id])
GO
ALTER TABLE [dbo].[Notifications] CHECK CONSTRAINT [FK_Notifications_BloodRequests]
GO
ALTER TABLE [dbo].[Notifications]  WITH CHECK ADD  CONSTRAINT [FK_Notifications_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
GO
ALTER TABLE [dbo].[Notifications] CHECK CONSTRAINT [FK_Notifications_Users]
GO
ALTER TABLE [dbo].[RequestResponses]  WITH CHECK ADD  CONSTRAINT [FK_RequestResponses_BloodRequests] FOREIGN KEY([BloodRequestId])
REFERENCES [dbo].[BloodRequests] ([Id])
GO
ALTER TABLE [dbo].[RequestResponses] CHECK CONSTRAINT [FK_RequestResponses_BloodRequests]
GO
ALTER TABLE [dbo].[RequestResponses]  WITH CHECK ADD  CONSTRAINT [FK_RequestResponses_DonorProfiles] FOREIGN KEY([DonorId])
REFERENCES [dbo].[DonorProfiles] ([Id])
GO
ALTER TABLE [dbo].[RequestResponses] CHECK CONSTRAINT [FK_RequestResponses_DonorProfiles]
GO
ALTER TABLE [HangFire].[JobParameter]  WITH CHECK ADD  CONSTRAINT [FK_HangFire_JobParameter_Job] FOREIGN KEY([JobId])
REFERENCES [HangFire].[Job] ([Id])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [HangFire].[JobParameter] CHECK CONSTRAINT [FK_HangFire_JobParameter_Job]
GO
ALTER TABLE [HangFire].[State]  WITH CHECK ADD  CONSTRAINT [FK_HangFire_State_Job] FOREIGN KEY([JobId])
REFERENCES [HangFire].[Job] ([Id])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [HangFire].[State] CHECK CONSTRAINT [FK_HangFire_State_Job]
GO
ALTER TABLE [dbo].[AIInteractionLogs]  WITH CHECK ADD  CONSTRAINT [CK_AIInteractionLogs_Duration] CHECK  (([DurationMs] IS NULL OR [DurationMs]>=(0)))
GO
ALTER TABLE [dbo].[AIInteractionLogs] CHECK CONSTRAINT [CK_AIInteractionLogs_Duration]
GO
ALTER TABLE [dbo].[AIInteractionLogs]  WITH CHECK ADD  CONSTRAINT [CK_AIInteractionLogs_Status] CHECK  (([Status]='Failed' OR [Status]='Success'))
GO
ALTER TABLE [dbo].[AIInteractionLogs] CHECK CONSTRAINT [CK_AIInteractionLogs_Status]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_BloodGroup] CHECK  (([BloodGroup]='O-' OR [BloodGroup]='O+' OR [BloodGroup]='AB-' OR [BloodGroup]='AB+' OR [BloodGroup]='B-' OR [BloodGroup]='B+' OR [BloodGroup]='A-' OR [BloodGroup]='A+'))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_BloodGroup]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_Latitude] CHECK  (([Latitude] IS NULL OR [Latitude]>=(-90) AND [Latitude]<=(90)))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_Latitude]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_Longitude] CHECK  (([Longitude] IS NULL OR [Longitude]>=(-180) AND [Longitude]<=(180)))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_Longitude]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_Status] CHECK  (([Status]='Expired' OR [Status]='Cancelled' OR [Status]='Fulfilled' OR [Status]='PartiallyFulfilled' OR [Status]='Open'))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_Status]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_Units] CHECK  (([UnitsRequired]>(0)))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_Units]
GO
ALTER TABLE [dbo].[BloodRequests]  WITH CHECK ADD  CONSTRAINT [CK_BloodRequests_Urgency] CHECK  (([Urgency]='Critical' OR [Urgency]='Urgent' OR [Urgency]='Normal'))
GO
ALTER TABLE [dbo].[BloodRequests] CHECK CONSTRAINT [CK_BloodRequests_Urgency]
GO
ALTER TABLE [dbo].[Donations]  WITH CHECK ADD  CONSTRAINT [CK_Donations_Status] CHECK  (([Status]='Cancelled' OR [Status]='Disputed' OR [Status]='Confirmed' OR [Status]='PendingRequesterConfirmation'))
GO
ALTER TABLE [dbo].[Donations] CHECK CONSTRAINT [CK_Donations_Status]
GO
ALTER TABLE [dbo].[DonorInvitations]  WITH CHECK ADD  CONSTRAINT [CK_DonorInvitations_Status] CHECK  (([Status]='Cancelled' OR [Status]='Declined' OR [Status]='Accepted' OR [Status]='Pending'))
GO
ALTER TABLE [dbo].[DonorInvitations] CHECK CONSTRAINT [CK_DonorInvitations_Status]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [CK_DonorProfiles_BloodGroup] CHECK  (([BloodGroup]='O-' OR [BloodGroup]='O+' OR [BloodGroup]='AB-' OR [BloodGroup]='AB+' OR [BloodGroup]='B-' OR [BloodGroup]='B+' OR [BloodGroup]='A-' OR [BloodGroup]='A+'))
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [CK_DonorProfiles_BloodGroup]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [CK_DonorProfiles_Latitude] CHECK  (([Latitude] IS NULL OR [Latitude]>=(-90) AND [Latitude]<=(90)))
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [CK_DonorProfiles_Latitude]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [CK_DonorProfiles_Longitude] CHECK  (([Longitude] IS NULL OR [Longitude]>=(-180) AND [Longitude]<=(180)))
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [CK_DonorProfiles_Longitude]
GO
ALTER TABLE [dbo].[DonorProfiles]  WITH CHECK ADD  CONSTRAINT [CK_DonorProfiles_VerificationStatus] CHECK  (([VerificationStatus]='Rejected' OR [VerificationStatus]='Verified' OR [VerificationStatus]='Pending'))
GO
ALTER TABLE [dbo].[DonorProfiles] CHECK CONSTRAINT [CK_DonorProfiles_VerificationStatus]
GO
ALTER TABLE [dbo].[RequestResponses]  WITH CHECK ADD  CONSTRAINT [CK_RequestResponses_Status] CHECK  (([Status]='Withdrawn' OR [Status]='Rejected' OR [Status]='Accepted' OR [Status]='Pending'))
GO
ALTER TABLE [dbo].[RequestResponses] CHECK CONSTRAINT [CK_RequestResponses_Status]
GO
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [CK_Users_Role] CHECK  (([Role]='Admin' OR [Role]='Requester' OR [Role]='Donor'))
GO
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [CK_Users_Role]
GO
/****** Object:  StoredProcedure [dbo].[usp_Admin_GetDashboardStatistics]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE   PROCEDURE [dbo].[usp_Admin_GetDashboardStatistics]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        -- User statistics
        COUNT(U.Id) AS TotalUsers,

        SUM(
            CASE WHEN U.IsActive = 1 THEN 1 ELSE 0 END
        ) AS ActiveUsers,

        -- Donor statistics
        COUNT(DP.Id) AS TotalDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Verified' THEN 1
                ELSE 0
            END
        ) AS VerifiedDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Pending' THEN 1
                ELSE 0
            END
        ) AS PendingDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Rejected' THEN 1
                ELSE 0
            END
        ) AS RejectedDonors,

        -- Blood request statistics
        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
        ) AS TotalBloodRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Open'
        ) AS OpenBloodRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'PartiallyFulfilled'
        ) AS PartiallyFulfilledRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Fulfilled'
        ) AS FulfilledRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Cancelled'
        ) AS CancelledRequests

    FROM dbo.Users U
    LEFT JOIN dbo.DonorProfiles DP
        ON DP.UserId = U.Id
        AND U.Role = 'Donor';
END;

GO
/****** Object:  StoredProcedure [dbo].[usp_Admin_GetPendingDonors]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[usp_Admin_GetPendingDonors]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        DP.Id AS DonorId,
        U.Id AS UserId,
        U.FullName,
        U.Email,
        U.PhoneNumber,
        DP.BloodGroup,
        C.Name AS City,
        C.State,
        DP.Latitude,
        DP.Longitude,
        DP.IsAvailable,
        DP.IsVerified,
        DP.VerificationStatus,
        DP.RejectionReason,
        DP.CreatedAt AS RegisteredAt
    FROM dbo.DonorProfiles DP
    INNER JOIN dbo.Users U
        ON DP.UserId = U.Id
    INNER JOIN dbo.Cities C
        ON DP.CityId = C.Id
    WHERE
        U.Role = 'Donor'
        AND U.IsActive = 1
        AND DP.VerificationStatus = 'Pending'
    ORDER BY DP.CreatedAt ASC;
END;

GO
/****** Object:  StoredProcedure [dbo].[usp_Admin_RejectDonor]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[usp_Admin_RejectDonor]
    @DonorId INT,
    @RejectionReason NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;

    IF NULLIF(LTRIM(RTRIM(@RejectionReason)), '') IS NULL
    BEGIN
        THROW 50002, 'Rejection reason is required.', 1;
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.DonorProfiles
        WHERE Id = @DonorId
          AND VerificationStatus = 'Pending'
    )
    BEGIN
        THROW 50003, 'Donor does not exist or is not pending verification.', 1;
    END;

    UPDATE dbo.DonorProfiles
    SET
        IsVerified = 0,
        VerificationStatus = 'Rejected',
        RejectionReason = @RejectionReason,
        IsAvailable = 0
    WHERE Id = @DonorId
      AND VerificationStatus = 'Pending';

    SELECT
        Id AS DonorId,
        UserId,
        IsVerified,
        VerificationStatus,
        RejectionReason,
        IsAvailable
    FROM dbo.DonorProfiles
    WHERE Id = @DonorId;
END;

GO
/****** Object:  StoredProcedure [dbo].[usp_Admin_VerifyDonor]    Script Date: 16-12-2026 10:02:19 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[usp_Admin_VerifyDonor]
    @DonorId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.DonorProfiles
        WHERE Id = @DonorId
          AND VerificationStatus = 'Pending'
    )
    BEGIN
        THROW 50001, 'Donor does not exist or is not pending verification.', 1;
    END;

    UPDATE dbo.DonorProfiles
    SET
        IsVerified = 1,
        VerificationStatus = 'Verified',
        RejectionReason = NULL
    WHERE Id = @DonorId
      AND VerificationStatus = 'Pending';

    SELECT
        Id AS DonorId,
        UserId,
        IsVerified,
        VerificationStatus,
        RejectionReason
    FROM dbo.DonorProfiles
    WHERE Id = @DonorId;
END;

GO
SET ARITHABORT ON
SET CONCAT_NULL_YIELDS_NULL ON
SET QUOTED_IDENTIFIER ON
SET ANSI_NULLS ON
SET ANSI_PADDING ON
SET ANSI_WARNINGS ON
SET NUMERIC_ROUNDABORT OFF
GO
/****** Object:  Index [IX_DonorProfiles_Location]    Script Date: 16-12-2026 10:02:19 ******/
CREATE SPATIAL INDEX [IX_DonorProfiles_Location] ON [dbo].[DonorProfiles]
(
	[Location]
)USING  GEOGRAPHY_AUTO_GRID 
WITH (
CELLS_PER_OBJECT = 12, PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON)
GO
