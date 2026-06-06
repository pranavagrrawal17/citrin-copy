-- SQL Script to update the LocationLogs table with the new telemetry fields
-- Please execute this on the company's SQL Server Database (ERP)

IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'IsIdle' AND Object_ID = Object_ID(N'LocationLogs'))
BEGIN
    ALTER TABLE LocationLogs ADD IsIdle bit NOT NULL DEFAULT 0;
END
GO

IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'IsMockLocation' AND Object_ID = Object_ID(N'LocationLogs'))
BEGIN
    ALTER TABLE LocationLogs ADD IsMockLocation bit NOT NULL DEFAULT 0;
END
GO

IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'Provider' AND Object_ID = Object_ID(N'LocationLogs'))
BEGIN
    ALTER TABLE LocationLogs ADD Provider nvarchar(50) NULL;
END
GO

IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'Speed' AND Object_ID = Object_ID(N'LocationLogs'))
BEGIN
    ALTER TABLE LocationLogs ADD Speed float NULL;
END
GO

IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'BatteryLevel' AND Object_ID = Object_ID(N'LocationLogs'))
BEGIN
    ALTER TABLE LocationLogs ADD BatteryLevel float NULL;
END
GO
