IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [EventType] nvarchar(100) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NULL,
        [AgentClientId] uniqueidentifier NULL,
        [Message] nvarchar(1000) NOT NULL,
        [DataJson] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [IpAddress] nvarchar(50) NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [PasswordHash] nvarchar(512) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE TABLE [AgentClients] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [MachineName] nvarchar(200) NOT NULL,
        [ApiKeyHash] nvarchar(512) NOT NULL,
        [ApiKeyPrefix] nvarchar(20) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [LastSeenAt] datetime2 NULL,
        CONSTRAINT [PK_AgentClients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AgentClients_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE TABLE [MobileDevices] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [DeviceName] nvarchar(200) NOT NULL,
        [PushToken] nvarchar(500) NULL,
        [Platform] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [LastSeenAt] datetime2 NULL,
        CONSTRAINT [PK_MobileDevices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MobileDevices_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE TABLE [ApprovalRequests] (
        [Id] uniqueidentifier NOT NULL,
        [AgentClientId] uniqueidentifier NOT NULL,
        [CorrelationId] nvarchar(100) NOT NULL,
        [RequestType] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [ContextJson] nvarchar(max) NULL,
        [OptionsJson] nvarchar(2000) NULL,
        [RecommendedOption] nvarchar(200) NULL,
        [DefaultOption] nvarchar(200) NULL,
        [RiskLevel] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [DeliveredAt] datetime2 NULL,
        [SeenAt] datetime2 NULL,
        [AnsweredAt] datetime2 NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [AnswerJson] nvarchar(max) NULL,
        [AnswerText] nvarchar(max) NULL,
        [ErrorMessage] nvarchar(1000) NULL,
        CONSTRAINT [PK_ApprovalRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ApprovalRequests_AgentClients_AgentClientId] FOREIGN KEY ([AgentClientId]) REFERENCES [AgentClients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AgentClients_ApiKeyHash] ON [AgentClients] ([ApiKeyHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AgentClients_UserId] ON [AgentClients] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApprovalRequests_AgentClientId_Status] ON [ApprovalRequests] ([AgentClientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApprovalRequests_CorrelationId] ON [ApprovalRequests] ([CorrelationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApprovalRequests_ExpiresAt] ON [ApprovalRequests] ([ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApprovalRequests_Status] ON [ApprovalRequests] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAt] ON [AuditLogs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [AuditLogs] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MobileDevices_UserId] ON [MobileDevices] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260504134918_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260504134918_InitialCreate', N'9.0.4');
END;

COMMIT;
GO

