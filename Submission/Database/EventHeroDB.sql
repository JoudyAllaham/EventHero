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
    WHERE [MigrationId] = N'20261125084227_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [CategoryId] int NOT NULL IDENTITY,
        [CategoryName] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125084227_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125084227_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125092253_SeedCategories'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'CategoryId', N'CategoryName', N'Description', N'IsActive') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] ON;
    EXEC(N'INSERT INTO [Categories] ([CategoryId], [CategoryName], [Description], [IsActive])
    VALUES (1, N''Security'', N''Fights, suspicious people or bags, unsafe behavior'', CAST(1 AS bit)),
    (2, N''Medical'', N''Injuries, fainting, anyone who needs a medic'', CAST(1 AS bit)),
    (3, N''Cleaning'', N''Spills, garbage, dirty or blocked areas'', CAST(1 AS bit)),
    (4, N''Lost Person'', N''Lost child or lost person, always critical'', CAST(1 AS bit)),
    (5, N''Crowd / Congestion'', N''Overcrowded gates, stands or exits'', CAST(1 AS bit)),
    (6, N''Fire or Smoke'', N''Fire, smoke or burning smell'', CAST(1 AS bit)),
    (7, N''Facility Damage'', N''Broken seats, doors, lights or toilets'', CAST(1 AS bit)),
    (8, N''Other'', N''Anything that does not fit the other types'', CAST(1 AS bit))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'CategoryId', N'CategoryName', N'Description', N'IsActive') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125092253_SeedCategories'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125092253_SeedCategories', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Categories]') AND [c].[name] = N'Description');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Categories] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Categories] ALTER COLUMN [Description] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Categories]') AND [c].[name] = N'CategoryName');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Categories] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Categories] ALTER COLUMN [CategoryName] nvarchar(50) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [Roles] (
        [RoleId] int NOT NULL IDENTITY,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([RoleId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [RoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_RoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RoleClaims_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([RoleId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [RefreshTokenId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([RefreshTokenId]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [UserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_UserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserClaims_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [UserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] int NOT NULL,
        CONSTRAINT [PK_UserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_UserLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] int NOT NULL,
        [RoleId] int NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([RoleId]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE TABLE [UserTokens] (
        [UserId] int NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] ON;
    EXEC(N'INSERT INTO [Roles] ([RoleId], [ConcurrencyStamp], [Name], [NormalizedName])
    VALUES (1, N''role-visitor'', N''Visitor'', N''VISITOR''),
    (2, N''role-admin'', N''Admin'', N''ADMIN''),
    (3, N''role-fieldteam'', N''FieldTeam'', N''FIELDTEAM'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_RoleClaims_RoleId] ON [RoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [Roles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_UserClaims_UserId] ON [UserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_UserLogins_UserId] ON [UserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [Users] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125095930_AddIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125095930_AddIdentity', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126154127_UpdateUsers'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'PhoneNumber');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Users] ALTER COLUMN [PhoneNumber] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126154127_UpdateUsers'
)
BEGIN
    ALTER TABLE [Users] ADD [StrikeCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126154127_UpdateUsers'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] ON;
    EXEC(N'INSERT INTO [Roles] ([RoleId], [ConcurrencyStamp], [Name], [NormalizedName])
    VALUES (4, N''role-superadmin'', N''SuperAdmin'', N''SUPERADMIN'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126154127_UpdateUsers'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_PhoneNumber] ON [Users] ([PhoneNumber]) WHERE [PhoneNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126154127_UpdateUsers'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126154127_UpdateUsers', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE TABLE [Events] (
        [EventId] int NOT NULL IDENTITY,
        [EventName] nvarchar(100) NOT NULL,
        [Venue] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [StartsAt] datetime2 NOT NULL,
        [EndsAt] datetime2 NOT NULL,
        [CenterLatitude] float NOT NULL,
        [CenterLongitude] float NOT NULL,
        [RadiusMeters] int NOT NULL,
        [AdminUserId] int NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([EventId]),
        CONSTRAINT [FK_Events_Users_AdminUserId] FOREIGN KEY ([AdminUserId]) REFERENCES [Users] ([UserId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE TABLE [Zones] (
        [ZoneId] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [ZoneName] nvarchar(50) NOT NULL,
        [Description] nvarchar(250) NULL,
        [Latitude] float NOT NULL,
        [Longitude] float NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Zones] PRIMARY KEY ([ZoneId]),
        CONSTRAINT [FK_Zones_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE TABLE [Incidents] (
        [IncidentId] int NOT NULL IDENTITY,
        [ReferenceNumber] nvarchar(20) NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [CategoryId] int NOT NULL,
        [EventId] int NOT NULL,
        [ZoneId] int NULL,
        [Latitude] float NOT NULL,
        [Longitude] float NOT NULL,
        [LocationDetails] nvarchar(200) NULL,
        [ContactPhone] nvarchar(20) NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ReporterId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [ResolvedAt] datetime2 NULL,
        CONSTRAINT [PK_Incidents] PRIMARY KEY ([IncidentId]),
        CONSTRAINT [FK_Incidents_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Incidents_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Incidents_Users_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Incidents_Zones_ZoneId] FOREIGN KEY ([ZoneId]) REFERENCES [Zones] ([ZoneId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EventId', N'AdminUserId', N'CenterLatitude', N'CenterLongitude', N'CreatedAt', N'Description', N'EndsAt', N'EventName', N'IsActive', N'RadiusMeters', N'StartsAt', N'Venue') AND [object_id] = OBJECT_ID(N'[Events]'))
        SET IDENTITY_INSERT [Events] ON;
    EXEC(N'INSERT INTO [Events] ([EventId], [AdminUserId], [CenterLatitude], [CenterLongitude], [CreatedAt], [Description], [EndsAt], [EventName], [IsActive], [RadiusMeters], [StartsAt], [Venue])
    VALUES (1, NULL, 25.4206E0, 51.490299999999998E0, ''2026-11-27T00:00:00.0000000Z'', N''Demo event for testing EventHero.'', ''2027-01-31T23:59:00.0000000Z'', N''EventHero Demo Final'', CAST(1 AS bit), 1500, ''2026-11-01T00:00:00.0000000Z'', N''Lusail Stadium, Doha'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EventId', N'AdminUserId', N'CenterLatitude', N'CenterLongitude', N'CreatedAt', N'Description', N'EndsAt', N'EventName', N'IsActive', N'RadiusMeters', N'StartsAt', N'Venue') AND [object_id] = OBJECT_ID(N'[Events]'))
        SET IDENTITY_INSERT [Events] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'Description', N'EventId', N'IsActive', N'Latitude', N'Longitude', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zones]'))
        SET IDENTITY_INSERT [Zones] ON;
    EXEC(N'INSERT INTO [Zones] ([ZoneId], [Description], [EventId], [IsActive], [Latitude], [Longitude], [ZoneName])
    VALUES (1, N''Main entrance, south side'', 1, CAST(1 AS bit), 25.417999999999999E0, 51.490299999999998E0, N''Gate 1''),
    (2, N''North entrance'', 1, CAST(1 AS bit), 25.423200000000001E0, 51.490299999999998E0, N''Gate 5''),
    (3, N''Seating, north side'', 1, CAST(1 AS bit), 25.422000000000001E0, 51.490000000000002E0, N''North Stand''),
    (4, N''Food and drinks area'', 1, CAST(1 AS bit), 25.420000000000002E0, 51.4925E0, N''Food Court''),
    (5, N''Main car park'', 1, CAST(1 AS bit), 25.416499999999999E0, 51.488E0, N''Parking A''),
    (6, N''First aid point'', 1, CAST(1 AS bit), 25.419499999999999E0, 51.488500000000002E0, N''Medical Tent'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'Description', N'EventId', N'IsActive', N'Latitude', N'Longitude', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zones]'))
        SET IDENTITY_INSERT [Zones] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE INDEX [IX_Events_AdminUserId] ON [Events] ([AdminUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE INDEX [IX_Incidents_CategoryId] ON [Incidents] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE INDEX [IX_Incidents_EventId_Status] ON [Incidents] ([EventId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Incidents_ReferenceNumber] ON [Incidents] ([ReferenceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE INDEX [IX_Incidents_ReporterId] ON [Incidents] ([ReporterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE INDEX [IX_Incidents_ZoneId] ON [Incidents] ([ZoneId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Zones_EventId_ZoneName] ON [Zones] ([EventId], [ZoneName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127181612_AddEventsZonesIncidents'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127181612_AddEventsZonesIncidents', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127235234_AddIncidentImages'
)
BEGIN
    CREATE TABLE [IncidentImages] (
        [ImageId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [FilePath] nvarchar(300) NOT NULL,
        [ImageType] nvarchar(10) NOT NULL,
        [UploadedById] int NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_IncidentImages] PRIMARY KEY ([ImageId]),
        CONSTRAINT [FK_IncidentImages_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_IncidentImages_Users_UploadedById] FOREIGN KEY ([UploadedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127235234_AddIncidentImages'
)
BEGIN
    CREATE INDEX [IX_IncidentImages_IncidentId] ON [IncidentImages] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127235234_AddIncidentImages'
)
BEGIN
    CREATE INDEX [IX_IncidentImages_UploadedById] ON [IncidentImages] ([UploadedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127235234_AddIncidentImages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127235234_AddIncidentImages', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE TABLE [FieldTeams] (
        [TeamId] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [TeamName] nvarchar(100) NOT NULL,
        [CategoryId] int NOT NULL,
        [ZoneId] int NULL,
        [Status] nvarchar(20) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FieldTeams] PRIMARY KEY ([TeamId]),
        CONSTRAINT [FK_FieldTeams_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FieldTeams_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FieldTeams_Zones_ZoneId] FOREIGN KEY ([ZoneId]) REFERENCES [Zones] ([ZoneId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE TABLE [Assignments] (
        [AssignmentId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [TeamId] int NOT NULL,
        [AssignedById] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [AssignedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_Assignments] PRIMARY KEY ([AssignmentId]),
        CONSTRAINT [FK_Assignments_FieldTeams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [FieldTeams] ([TeamId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assignments_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assignments_Users_AssignedById] FOREIGN KEY ([AssignedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE TABLE [TeamMembers] (
        [TeamId] int NOT NULL,
        [UserId] int NOT NULL,
        [JoinedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeamMembers] PRIMARY KEY ([TeamId], [UserId]),
        CONSTRAINT [FK_TeamMembers_FieldTeams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [FieldTeams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] ON;
    EXEC(N'INSERT INTO [FieldTeams] ([TeamId], [CategoryId], [CreatedAt], [EventId], [IsActive], [Status], [TeamName], [ZoneId])
    VALUES (1, 2, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Medical Team A - Medical Tent'', 6),
    (2, 1, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Security Team A - Gate 1'', 1),
    (3, 3, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Cleaning Team A - Food Court'', 4),
    (4, 4, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Lost Person Team - Gate 5'', 2)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_Assignments_AssignedById] ON [Assignments] ([AssignedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_Assignments_IncidentId] ON [Assignments] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_Assignments_TeamId_Status] ON [Assignments] ([TeamId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_FieldTeams_CategoryId] ON [FieldTeams] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FieldTeams_EventId_TeamName] ON [FieldTeams] ([EventId], [TeamName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_FieldTeams_ZoneId] ON [FieldTeams] ([ZoneId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    CREATE INDEX [IX_TeamMembers_UserId] ON [TeamMembers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128101201_AddTeamsAndAssignments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128101201_AddTeamsAndAssignments', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128134147_AddAiAnalyses'
)
BEGIN
    CREATE TABLE [AIAnalyses] (
        [AnalysisId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [SuggestedCategoryId] int NULL,
        [Confidence] float NOT NULL,
        [Reason] nvarchar(300) NULL,
        [Model] nvarchar(50) NOT NULL,
        [Accepted] bit NULL,
        [DecidedById] int NULL,
        [DecidedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AIAnalyses] PRIMARY KEY ([AnalysisId]),
        CONSTRAINT [FK_AIAnalyses_Categories_SuggestedCategoryId] FOREIGN KEY ([SuggestedCategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AIAnalyses_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_AIAnalyses_Users_DecidedById] FOREIGN KEY ([DecidedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128134147_AddAiAnalyses'
)
BEGIN
    CREATE INDEX [IX_AIAnalyses_DecidedById] ON [AIAnalyses] ([DecidedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128134147_AddAiAnalyses'
)
BEGIN
    CREATE INDEX [IX_AIAnalyses_IncidentId] ON [AIAnalyses] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128134147_AddAiAnalyses'
)
BEGIN
    CREATE INDEX [IX_AIAnalyses_SuggestedCategoryId] ON [AIAnalyses] ([SuggestedCategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128134147_AddAiAnalyses'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128134147_AddAiAnalyses', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129072809_AddAiPriorityAndSummary'
)
BEGIN
    ALTER TABLE [AIAnalyses] ADD [SuggestedPriority] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129072809_AddAiPriorityAndSummary'
)
BEGIN
    ALTER TABLE [AIAnalyses] ADD [Summary] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129072809_AddAiPriorityAndSummary'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129072809_AddAiPriorityAndSummary', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [LogId] int NOT NULL IDENTITY,
        [UserId] int NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityName] nvarchar(50) NOT NULL,
        [EntityId] int NOT NULL,
        [Details] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([LogId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    CREATE TABLE [ReportUpdates] (
        [UpdateId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [UserId] int NOT NULL,
        [OldStatus] nvarchar(20) NULL,
        [NewStatus] nvarchar(20) NOT NULL,
        [Note] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReportUpdates] PRIMARY KEY ([UpdateId]),
        CONSTRAINT [FK_ReportUpdates_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ReportUpdates_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAt] ON [AuditLogs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    CREATE INDEX [IX_ReportUpdates_IncidentId_CreatedAt] ON [ReportUpdates] ([IncidentId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    CREATE INDEX [IX_ReportUpdates_UserId] ON [ReportUpdates] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129094545_AddReportUpdatesAndAuditLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129094545_AddReportUpdatesAndAuditLogs', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129202415_AddNotifications'
)
BEGIN
    CREATE TABLE [Notifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [IncidentId] int NULL,
        [IsRead] bit NOT NULL,
        [ReadAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [FK_Notifications_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE SET NULL,
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129202415_AddNotifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_IncidentId] ON [Notifications] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129202415_AddNotifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId_IsRead_CreatedAt] ON [Notifications] ([UserId], [IsRead], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129202415_AddNotifications'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129202415_AddNotifications', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    ALTER TABLE [Notifications] ADD [ImageUrl] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    ALTER TABLE [Incidents] ADD [DuplicateOfIncidentId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE TABLE [LostChildren] (
        [IncidentId] int NOT NULL,
        [ChildName] nvarchar(60) NOT NULL,
        [Age] int NOT NULL,
        [Clothes] nvarchar(200) NOT NULL,
        [LastSeenZoneId] int NULL,
        [PhotoImageId] int NULL,
        [IsFound] bit NOT NULL,
        [FoundAt] datetime2 NULL,
        [FoundById] int NULL,
        CONSTRAINT [PK_LostChildren] PRIMARY KEY ([IncidentId]),
        CONSTRAINT [FK_LostChildren_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_LostChildren_Zones_LastSeenZoneId] FOREIGN KEY ([LastSeenZoneId]) REFERENCES [Zones] ([ZoneId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE TABLE [WeatherReadings] (
        [ReadingId] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [TemperatureC] float NOT NULL,
        [FeelsLikeC] float NOT NULL,
        [HumidityPercent] int NOT NULL,
        [IsHeatAlert] bit NOT NULL,
        [CheckedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_WeatherReadings] PRIMARY KEY ([ReadingId]),
        CONSTRAINT [FK_WeatherReadings_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE INDEX [IX_Incidents_DuplicateOfIncidentId] ON [Incidents] ([DuplicateOfIncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE INDEX [IX_LostChildren_IsFound] ON [LostChildren] ([IsFound]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE INDEX [IX_LostChildren_LastSeenZoneId] ON [LostChildren] ([LastSeenZoneId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    CREATE INDEX [IX_WeatherReadings_EventId_CheckedAt] ON [WeatherReadings] ([EventId], [CheckedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    ALTER TABLE [Incidents] ADD CONSTRAINT [FK_Incidents_Incidents_DuplicateOfIncidentId] FOREIGN KEY ([DuplicateOfIncidentId]) REFERENCES [Incidents] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129212207_AddLostChildrenWeatherDuplicates'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129212207_AddLostChildrenWeatherDuplicates', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    ALTER TABLE [Events] ADD [Type] nvarchar(20) NOT NULL DEFAULT N'Other';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    EXEC(N'UPDATE [Events] SET [Type] = N''Match''
    WHERE [EventId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EventId', N'AdminUserId', N'CenterLatitude', N'CenterLongitude', N'CreatedAt', N'Description', N'EndsAt', N'EventName', N'IsActive', N'RadiusMeters', N'StartsAt', N'Type', N'Venue') AND [object_id] = OBJECT_ID(N'[Events]'))
        SET IDENTITY_INSERT [Events] ON;
    EXEC(N'INSERT INTO [Events] ([EventId], [AdminUserId], [CenterLatitude], [CenterLongitude], [CreatedAt], [Description], [EndsAt], [EventName], [IsActive], [RadiusMeters], [StartsAt], [Type], [Venue])
    VALUES (2, NULL, 25.3584E0, 51.526499999999999E0, ''2026-12-02T00:00:00.0000000Z'', N''Demo concert.'', ''2027-01-31T23:59:00.0000000Z'', N''Doha Jazz Night'', CAST(1 AS bit), 500, ''2026-11-01T00:00:00.0000000Z'', N''Concert'', N''Katara Amphitheatre, Doha''),
    (3, NULL, 25.3218E0, 51.528700000000001E0, ''2026-12-02T00:00:00.0000000Z'', N''Demo expo.'', ''2027-01-31T23:59:00.0000000Z'', N''Qatar Tech Expo'', CAST(1 AS bit), 500, ''2026-11-01T00:00:00.0000000Z'', N''Expo'', N''Doha Exhibition and Convention Center''),
    (4, NULL, 25.300000000000001E0, 51.530000000000001E0, ''2026-12-02T00:00:00.0000000Z'', N''Demo marathon.'', ''2027-01-31T23:59:00.0000000Z'', N''Doha Corniche Run'', CAST(1 AS bit), 3000, ''2026-11-01T00:00:00.0000000Z'', N''Marathon'', N''Doha Corniche''),
    (5, NULL, 25.289999999999999E0, 51.531999999999996E0, ''2026-12-02T00:00:00.0000000Z'', N''Demo festival.'', ''2027-01-31T23:59:00.0000000Z'', N''Winter Food Festival'', CAST(1 AS bit), 600, ''2026-11-01T00:00:00.0000000Z'', N''Festival'', N''Hotel Park, Doha'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EventId', N'AdminUserId', N'CenterLatitude', N'CenterLongitude', N'CreatedAt', N'Description', N'EndsAt', N'EventName', N'IsActive', N'RadiusMeters', N'StartsAt', N'Type', N'Venue') AND [object_id] = OBJECT_ID(N'[Events]'))
        SET IDENTITY_INSERT [Events] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'Description', N'EventId', N'IsActive', N'Latitude', N'Longitude', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zones]'))
        SET IDENTITY_INSERT [Zones] ON;
    EXEC(N'INSERT INTO [Zones] ([ZoneId], [Description], [EventId], [IsActive], [Latitude], [Longitude], [ZoneName])
    VALUES (7, N''Entrance and tickets'', 2, CAST(1 AS bit), 25.356999999999999E0, 51.525500000000001E0, N''Main Gate''),
    (8, N''Standing area near the stage'', 2, CAST(1 AS bit), 25.358599999999999E0, 51.526800000000001E0, N''Stage Front''),
    (9, N''Food and drinks'', 2, CAST(1 AS bit), 25.359200000000001E0, 51.525700000000001E0, N''Food Stalls''),
    (10, N''First aid point'', 2, CAST(1 AS bit), 25.357700000000001E0, 51.527200000000001E0, N''First Aid''),
    (11, N''Entrance and badges'', 3, CAST(1 AS bit), 25.320900000000002E0, 51.528300000000002E0, N''Main Entrance''),
    (12, N''Exhibitors, startups'', 3, CAST(1 AS bit), 25.322199999999999E0, 51.527999999999999E0, N''Hall A''),
    (13, N''Exhibitors, big companies'', 3, CAST(1 AS bit), 25.321400000000001E0, 51.529400000000003E0, N''Hall B''),
    (14, N''First aid point'', 3, CAST(1 AS bit), 25.322500000000002E0, 51.529200000000003E0, N''First Aid''),
    (15, N''Start and finish'', 4, CAST(1 AS bit), 25.2896E0, 51.542000000000002E0, N''Start Line''),
    (16, N''Water and toilets'', 4, CAST(1 AS bit), 25.305E0, 51.526000000000003E0, N''KM 5 Water Station''),
    (17, N''Turning point'', 4, CAST(1 AS bit), 25.317E0, 51.519500000000001E0, N''KM 10 Turn''),
    (18, N''First aid near the finish'', 4, CAST(1 AS bit), 25.292999999999999E0, 51.537999999999997E0, N''Medical Point''),
    (19, N''Entrance and tickets'', 5, CAST(1 AS bit), 25.289300000000001E0, 51.531100000000002E0, N''Entrance''),
    (20, N''Food trucks'', 5, CAST(1 AS bit), 25.290299999999998E0, 51.532299999999999E0, N''Food Lane''),
    (21, N''Games for children'', 5, CAST(1 AS bit), 25.290800000000001E0, 51.531500000000001E0, N''Kids Area''),
    (22, N''First aid point'', 5, CAST(1 AS bit), 25.2897E0, 51.532800000000002E0, N''First Aid'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'Description', N'EventId', N'IsActive', N'Latitude', N'Longitude', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zones]'))
        SET IDENTITY_INSERT [Zones] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] ON;
    EXEC(N'INSERT INTO [FieldTeams] ([TeamId], [CategoryId], [CreatedAt], [EventId], [IsActive], [Status], [TeamName], [ZoneId])
    VALUES (5, 2, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Medical Team - First Aid'', 10),
    (6, 1, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Security Team - Main Gate'', 7),
    (7, 3, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Cleaning Team - Food Stalls'', 9),
    (8, 4, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Lost Person Team - Stage Front'', 8),
    (9, 2, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Medical Team - First Aid'', 14),
    (10, 1, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Security Team - Main Entrance'', 11),
    (11, 3, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Cleaning Team - Hall B'', 13),
    (12, 4, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Lost Person Team - Hall A'', 12),
    (13, 2, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Medical Team - Medical Point'', 18),
    (14, 1, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Security Team - Start Line'', 15),
    (15, 3, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Cleaning Team - KM 10 Turn'', 17),
    (16, 4, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Lost Person Team - KM 5 Water Station'', 16),
    (17, 2, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Medical Team - First Aid'', 22),
    (18, 1, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Security Team - Entrance'', 19),
    (19, 3, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Cleaning Team - Kids Area'', 21),
    (20, 4, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Lost Person Team - Food Lane'', 20)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202095742_AddEventTypesAndDemoEvents'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202095742_AddEventTypesAndDemoEvents', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    ALTER TABLE [IncidentImages] ADD [IsLivePhoto] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    ALTER TABLE [Assignments] ADD [CheckIsReal] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    ALTER TABLE [Assignments] ADD [Kind] nvarchar(10) NOT NULL DEFAULT N'Fix';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    CREATE TABLE [TeamReviews] (
        [ReviewId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [EventId] int NOT NULL,
        [TeamId] int NOT NULL,
        [ReviewerId] int NOT NULL,
        [Stars] int NOT NULL,
        [Comment] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeamReviews] PRIMARY KEY ([ReviewId]),
        CONSTRAINT [CK_TeamReviews_Stars] CHECK ([Stars] BETWEEN 1 AND 5),
        CONSTRAINT [FK_TeamReviews_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamReviews_FieldTeams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [FieldTeams] ([TeamId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamReviews_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamReviews_Users_ReviewerId] FOREIGN KEY ([ReviewerId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Medical Group A - Medical Tent''
    WHERE [TeamId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Security Group A - Gate 1''
    WHERE [TeamId] = 2;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Cleaning Group A - Food Court''
    WHERE [TeamId] = 3;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Lost Person Group A - Gate 5''
    WHERE [TeamId] = 4;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Medical Group A - First Aid''
    WHERE [TeamId] = 5;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Security Group A - Main Gate''
    WHERE [TeamId] = 6;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Cleaning Group A - Food Stalls''
    WHERE [TeamId] = 7;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Lost Person Group A - Stage Front''
    WHERE [TeamId] = 8;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Medical Group A - First Aid''
    WHERE [TeamId] = 9;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Security Group A - Main Entrance''
    WHERE [TeamId] = 10;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Cleaning Group A - Hall B''
    WHERE [TeamId] = 11;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Lost Person Group A - Hall A''
    WHERE [TeamId] = 12;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Medical Group A - Medical Point''
    WHERE [TeamId] = 13;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Security Group A - Start Line''
    WHERE [TeamId] = 14;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Cleaning Group A - KM 10 Turn''
    WHERE [TeamId] = 15;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Lost Person Group A - KM 5 Water Station''
    WHERE [TeamId] = 16;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Medical Group A - First Aid''
    WHERE [TeamId] = 17;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Security Group A - Entrance''
    WHERE [TeamId] = 18;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Cleaning Group A - Kids Area''
    WHERE [TeamId] = 19;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    EXEC(N'UPDATE [FieldTeams] SET [TeamName] = N''Lost Person Group A - Food Lane''
    WHERE [TeamId] = 20;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] ON;
    EXEC(N'INSERT INTO [FieldTeams] ([TeamId], [CategoryId], [CreatedAt], [EventId], [IsActive], [Status], [TeamName], [ZoneId])
    VALUES (21, 2, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Medical Group B - North Stand'', 3),
    (22, 1, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Security Group B - Gate 5'', 2),
    (23, 3, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Cleaning Group B - Parking A'', 5),
    (24, 4, ''2026-11-28T00:00:00.0000000Z'', 1, CAST(1 AS bit), N''Available'', N''Lost Person Group B - North Stand'', 3),
    (25, 2, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Medical Group B - Stage Front'', 8),
    (26, 1, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Security Group B - Food Stalls'', 9),
    (27, 3, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Cleaning Group B - Main Gate'', 7),
    (28, 4, ''2026-12-02T00:00:00.0000000Z'', 2, CAST(1 AS bit), N''Available'', N''Lost Person Group B - First Aid'', 10),
    (29, 2, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Medical Group B - Hall A'', 12),
    (30, 1, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Security Group B - Hall B'', 13),
    (31, 3, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Cleaning Group B - Main Entrance'', 11),
    (32, 4, ''2026-12-02T00:00:00.0000000Z'', 3, CAST(1 AS bit), N''Available'', N''Lost Person Group B - First Aid'', 14),
    (33, 2, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Medical Group B - KM 5 Water Station'', 16),
    (34, 1, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Security Group B - KM 10 Turn'', 17),
    (35, 3, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Cleaning Group B - Start Line'', 15),
    (36, 4, ''2026-12-02T00:00:00.0000000Z'', 4, CAST(1 AS bit), N''Available'', N''Lost Person Group B - Medical Point'', 18),
    (37, 2, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Medical Group B - Food Lane'', 20),
    (38, 1, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Security Group B - Kids Area'', 21),
    (39, 3, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Cleaning Group B - Entrance'', 19),
    (40, 4, ''2026-12-02T00:00:00.0000000Z'', 5, CAST(1 AS bit), N''Available'', N''Lost Person Group B - First Aid'', 22)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'TeamId', N'CategoryId', N'CreatedAt', N'EventId', N'IsActive', N'Status', N'TeamName', N'ZoneId') AND [object_id] = OBJECT_ID(N'[FieldTeams]'))
        SET IDENTITY_INSERT [FieldTeams] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    CREATE INDEX [IX_TeamReviews_EventId_TeamId] ON [TeamReviews] ([EventId], [TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TeamReviews_IncidentId] ON [TeamReviews] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    CREATE INDEX [IX_TeamReviews_ReviewerId] ON [TeamReviews] ([ReviewerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    CREATE INDEX [IX_TeamReviews_TeamId] ON [TeamReviews] ([TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202220236_Day19ConnectedFlow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202220236_Day19ConnectedFlow', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    ALTER TABLE [Assignments] ADD [TeamLatitude] float NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    ALTER TABLE [Assignments] ADD [TeamLocationAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    ALTER TABLE [Assignments] ADD [TeamLongitude] float NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    CREATE TABLE [ReportMessages] (
        [MessageId] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [UserId] int NOT NULL,
        [Text] nvarchar(500) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReportMessages] PRIMARY KEY ([MessageId]),
        CONSTRAINT [FK_ReportMessages_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([IncidentId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ReportMessages_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    CREATE INDEX [IX_ReportMessages_IncidentId_CreatedAt] ON [ReportMessages] ([IncidentId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    CREATE INDEX [IX_ReportMessages_UserId] ON [ReportMessages] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222643_Day19ChatAndTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202222643_Day19ChatAndTracking', N'10.0.15');
END;

COMMIT;
GO

