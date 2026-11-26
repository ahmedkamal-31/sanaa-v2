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
GO

CREATE TABLE [AspNetRoles] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(max) NOT NULL,
    [ProfileImageUrl] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [IsDemo] bit NOT NULL,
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
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ServiceCategories] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Icon] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_ServiceCategories] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] int NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [CraftsmanProfiles] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Profession] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Skills] nvarchar(max) NULL,
    [ExperienceYears] int NOT NULL,
    [ApprovalStatus] nvarchar(20) NOT NULL,
    [AverageRating] float NOT NULL,
    [ReviewCount] int NOT NULL,
    [Latitude] float NULL,
    [Longitude] float NULL,
    [City] nvarchar(450) NOT NULL,
    [Area] nvarchar(max) NOT NULL,
    [ServiceRadiusKm] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_CraftsmanProfiles] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CraftsmanProfiles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Notifications] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Title] nvarchar(max) NOT NULL,
    [Body] nvarchar(max) NOT NULL,
    [Type] nvarchar(30) NOT NULL,
    [RelatedEntityId] nvarchar(max) NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Bookings] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] int NOT NULL,
    [CraftsmanProfileId] int NOT NULL,
    [ServiceCategoryId] int NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [PreferredDate] nvarchar(450) NOT NULL,
    [PreferredTime] nvarchar(450) NOT NULL,
    [ServiceAddress] nvarchar(max) NOT NULL,
    [Latitude] float NULL,
    [Longitude] float NULL,
    [Status] nvarchar(20) NOT NULL,
    [RejectionReason] nvarchar(max) NULL,
    [CancellationReason] nvarchar(max) NULL,
    [CancelledByRole] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [ReminderSent] bit NOT NULL,
    [CompletedAt] datetime2 NULL,
    CONSTRAINT [PK_Bookings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Bookings_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_ServiceCategories_ServiceCategoryId] FOREIGN KEY ([ServiceCategoryId]) REFERENCES [ServiceCategories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Conversations] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] int NOT NULL,
    [CraftsmanProfileId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [LastMessageAt] datetime2 NULL,
    CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Conversations_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Conversations_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CraftsmanAvailabilities] (
    [Id] int NOT NULL IDENTITY,
    [CraftsmanProfileId] int NOT NULL,
    [DayOfWeek] int NOT NULL,
    [StartTime] nvarchar(max) NOT NULL,
    [EndTime] nvarchar(max) NOT NULL,
    [IsAvailable] bit NOT NULL,
    CONSTRAINT [PK_CraftsmanAvailabilities] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CraftsmanAvailabilities_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [CraftsmanCategories] (
    [CraftsmanProfileId] int NOT NULL,
    [ServiceCategoryId] int NOT NULL,
    CONSTRAINT [PK_CraftsmanCategories] PRIMARY KEY ([CraftsmanProfileId], [ServiceCategoryId]),
    CONSTRAINT [FK_CraftsmanCategories_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CraftsmanCategories_ServiceCategories_ServiceCategoryId] FOREIGN KEY ([ServiceCategoryId]) REFERENCES [ServiceCategories] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [PortfolioItems] (
    [Id] int NOT NULL IDENTITY,
    [CraftsmanProfileId] int NOT NULL,
    [Title] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [ImageUrl] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PortfolioItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PortfolioItems_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [UnavailableDates] (
    [Id] int NOT NULL IDENTITY,
    [CraftsmanProfileId] int NOT NULL,
    [Date] nvarchar(450) NOT NULL,
    [Reason] nvarchar(max) NULL,
    CONSTRAINT [PK_UnavailableDates] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UnavailableDates_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [BookingAttachments] (
    [Id] int NOT NULL IDENTITY,
    [BookingId] int NOT NULL,
    [ImageUrl] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_BookingAttachments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BookingAttachments_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Reviews] (
    [Id] int NOT NULL IDENTITY,
    [BookingId] int NOT NULL,
    [CustomerId] int NOT NULL,
    [CraftsmanProfileId] int NOT NULL,
    [Rating] int NOT NULL,
    [Comment] nvarchar(max) NULL,
    [IsVisible] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Review_Rating] CHECK ("Rating" BETWEEN 1 AND 5),
    CONSTRAINT [FK_Reviews_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Reviews_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Reviews_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Messages] (
    [Id] int NOT NULL IDENTITY,
    [ConversationId] int NOT NULL,
    [SenderId] int NOT NULL,
    [Content] nvarchar(max) NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Messages_AspNetUsers_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Messages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Reports] (
    [Id] int NOT NULL IDENTITY,
    [ReporterUserId] int NOT NULL,
    [TargetType] nvarchar(20) NOT NULL,
    [CraftsmanProfileId] int NULL,
    [ReviewId] int NULL,
    [Reason] nvarchar(500) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ResolvedAt] datetime2 NULL,
    [ResolvedByAdminId] int NULL,
    [ResolutionNote] nvarchar(500) NULL,
    CONSTRAINT [PK_Reports] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Reports_AspNetUsers_ReporterUserId] FOREIGN KEY ([ReporterUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Reports_CraftsmanProfiles_CraftsmanProfileId] FOREIGN KEY ([CraftsmanProfileId]) REFERENCES [CraftsmanProfiles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Reports_Reviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [Reviews] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE INDEX [IX_BookingAttachments_BookingId] ON [BookingAttachments] ([BookingId]);
GO

CREATE INDEX [IX_Bookings_CraftsmanProfileId_Status] ON [Bookings] ([CraftsmanProfileId], [Status]);
GO

CREATE INDEX [IX_Bookings_CustomerId] ON [Bookings] ([CustomerId]);
GO

CREATE UNIQUE INDEX [IX_Bookings_CustomerId_CraftsmanProfileId_PreferredDate_PreferredTime] ON [Bookings] ([CustomerId], [CraftsmanProfileId], [PreferredDate], [PreferredTime]) WHERE [Status] IN ('Pending','Accepted','Confirmed','InProgress');
GO

CREATE INDEX [IX_Bookings_ServiceCategoryId] ON [Bookings] ([ServiceCategoryId]);
GO

CREATE INDEX [IX_Conversations_CraftsmanProfileId] ON [Conversations] ([CraftsmanProfileId]);
GO

CREATE UNIQUE INDEX [IX_Conversations_CustomerId_CraftsmanProfileId] ON [Conversations] ([CustomerId], [CraftsmanProfileId]);
GO

CREATE INDEX [IX_CraftsmanAvailabilities_CraftsmanProfileId_DayOfWeek] ON [CraftsmanAvailabilities] ([CraftsmanProfileId], [DayOfWeek]);
GO

CREATE INDEX [IX_CraftsmanCategories_ServiceCategoryId] ON [CraftsmanCategories] ([ServiceCategoryId]);
GO

CREATE INDEX [IX_CraftsmanProfiles_ApprovalStatus] ON [CraftsmanProfiles] ([ApprovalStatus]);
GO

CREATE INDEX [IX_CraftsmanProfiles_AverageRating] ON [CraftsmanProfiles] ([AverageRating]);
GO

CREATE INDEX [IX_CraftsmanProfiles_City] ON [CraftsmanProfiles] ([City]);
GO

CREATE UNIQUE INDEX [IX_CraftsmanProfiles_UserId] ON [CraftsmanProfiles] ([UserId]);
GO

CREATE INDEX [IX_Messages_ConversationId] ON [Messages] ([ConversationId]);
GO

CREATE INDEX [IX_Messages_SenderId] ON [Messages] ([SenderId]);
GO

CREATE INDEX [IX_Notifications_UserId_IsRead] ON [Notifications] ([UserId], [IsRead]);
GO

CREATE INDEX [IX_PortfolioItems_CraftsmanProfileId] ON [PortfolioItems] ([CraftsmanProfileId]);
GO

CREATE INDEX [IX_Reports_CraftsmanProfileId] ON [Reports] ([CraftsmanProfileId]);
GO

CREATE UNIQUE INDEX [IX_Reports_ReporterUserId_CraftsmanProfileId] ON [Reports] ([ReporterUserId], [CraftsmanProfileId]) WHERE [CraftsmanProfileId] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_Reports_ReporterUserId_ReviewId] ON [Reports] ([ReporterUserId], [ReviewId]) WHERE [ReviewId] IS NOT NULL;
GO

CREATE INDEX [IX_Reports_ReviewId] ON [Reports] ([ReviewId]);
GO

CREATE INDEX [IX_Reports_Status] ON [Reports] ([Status]);
GO

CREATE UNIQUE INDEX [IX_Reviews_BookingId] ON [Reviews] ([BookingId]);
GO

CREATE INDEX [IX_Reviews_CraftsmanProfileId] ON [Reviews] ([CraftsmanProfileId]);
GO

CREATE INDEX [IX_Reviews_CustomerId] ON [Reviews] ([CustomerId]);
GO

CREATE UNIQUE INDEX [IX_UnavailableDates_CraftsmanProfileId_Date] ON [UnavailableDates] ([CraftsmanProfileId], [Date]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261126015327_InitialCreate', N'8.0.11');
GO

COMMIT;
GO

