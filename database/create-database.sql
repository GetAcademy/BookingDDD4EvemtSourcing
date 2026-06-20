USE master;
GO

IF DB_ID(N'BookingDDD') IS NULL
BEGIN
    CREATE DATABASE BookingDDD;
END;
GO

USE BookingDDD;
GO

IF OBJECT_ID(N'dbo.EventStore', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EventStore
    (
        Id uniqueidentifier NOT NULL,
        AggregateId uniqueidentifier NOT NULL,
        AggregateType nvarchar(100) NOT NULL,
        Version int NOT NULL,
        EventType nvarchar(200) NOT NULL,
        Payload nvarchar(max) NOT NULL,
        OccurredAtUtc datetime2(3) NOT NULL,
        CONSTRAINT PK_EventStore PRIMARY KEY (Id),
        CONSTRAINT UQ_EventStore_AggregateId_Version
            UNIQUE (AggregateId, Version)
    );

    CREATE INDEX IX_EventStore_AggregateId_Version
        ON dbo.EventStore(AggregateId, Version);
END;
GO

IF OBJECT_ID(N'dbo.Resources', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Resources
    (
        Id uniqueidentifier NOT NULL,
        Name nvarchar(200) NOT NULL,
        OpensAtHour tinyint NOT NULL,
        ClosesAtHour tinyint NOT NULL,
        CONSTRAINT PK_Resources PRIMARY KEY (Id),
        CONSTRAINT CK_Resources_OpeningHours CHECK
            (OpensAtHour < ClosesAtHour AND ClosesAtHour <= 23)
    );
END;
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings
    (
        Id uniqueidentifier NOT NULL,
        ResourceId uniqueidentifier NOT NULL,
        StartTime datetime2(0) NOT NULL,
        EndTime datetime2(0) NOT NULL,
        Status tinyint NOT NULL,
        CONSTRAINT PK_Bookings PRIMARY KEY (Id),
        CONSTRAINT FK_Bookings_Resources FOREIGN KEY (ResourceId)
            REFERENCES dbo.Resources(Id),
        CONSTRAINT CK_Bookings_Period CHECK (StartTime < EndTime),
        CONSTRAINT CK_Bookings_Status CHECK (Status IN (1, 2))
    );

    CREATE INDEX IX_Bookings_ResourceId_StartTime
        ON dbo.Bookings(ResourceId, StartTime)
        INCLUDE (EndTime, Status);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.EventStore
    WHERE AggregateId = '00000000-0000-0000-0000-000000000000'
      AND Version = 1
)
BEGIN
    INSERT INTO dbo.EventStore
        (Id, AggregateId, AggregateType, Version, EventType, Payload,
         OccurredAtUtc)
    VALUES
        (
            NEWID(),
            '00000000-0000-0000-0000-000000000000',
            N'Resource',
            1,
            N'ResourceCreated',
            N'{"resourceId":{"value":"00000000-0000-0000-0000-000000000000"},"name":"Meeting room A","opensAtHour":8,"closesAtHour":16}',
            SYSUTCDATETIME()
        );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.Resources
    WHERE Id = '00000000-0000-0000-0000-000000000000'
)
BEGIN
    INSERT INTO dbo.Resources (Id, Name, OpensAtHour, ClosesAtHour)
    VALUES
    (
        '00000000-0000-0000-0000-000000000000',
        N'Meeting room A',
        8,
        16
    );
END;
GO
