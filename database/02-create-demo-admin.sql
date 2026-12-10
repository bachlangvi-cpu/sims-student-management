-- Run after 01-setup-sims.sql on a local development database.
-- Replace NULL with your chosen local demo password, e.g. N'<your local password>'.
USE [Sims08201];
GO

SET XACT_ABORT ON;
DECLARE @DemoUsername nvarchar(50) = N'sims_demo_admin';
DECLARE @DemoEmail nvarchar(50) = N'admin@example.test';
DECLARE @DemoPassword nvarchar(4000) = NULL;

IF EXISTS (SELECT 1 FROM dbo.Users WHERE Uername = @DemoUsername)
BEGIN
    PRINT N'This demo username is already registered. No account was changed.';
    RETURN;
END;
IF @DemoPassword IS NULL OR LEN(@DemoPassword) < 5 OR LEN(@DemoPassword) > 72
    THROW 51001, 'Set a local demo password between 5 and 72 characters.', 1;

INSERT dbo.Users (Uername, Passwork, Email, [Role], [Status], CretedAt, DisplayName)
VALUES (@DemoUsername, @DemoPassword, @DemoEmail, N'Admin', 1, SYSUTCDATETIME(), N'SIMS Demo Admin');
GO
