/*
  Adds the owner-approved Soltec metadata columns to the existing staging table.
  Review source SmartManagement.Control_ProgramStamping_Status.ID type first.
  The application stores source ID as bigint (safe for SQL int/bigint identifiers).
  This script is intentionally not executed by the application.
*/
USE [jtecweb2];
GO

IF DB_NAME() <> N'jtecweb2'
    THROW 51000, 'Refusing to run outside jtecweb2.', 1;
GO

IF OBJECT_ID(N'dbo.temp_report_seltec_dap', N'U') IS NULL
    THROW 51001, 'dbo.temp_report_seltec_dap does not exist in jtecweb2.', 1;
GO

IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVMetadataID') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVMetadataID bigint NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVTimeInput') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVTimeInput datetime NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVMemberInput') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVMemberInput varchar(15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVNameMemberInput') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVNameMemberInput nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVNumberLot') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVNumberLot varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVCodeProduct') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVCodeProduct varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO
IF COL_LENGTH(N'dbo.temp_report_seltec_dap', N'SVNumberCable') IS NULL
    ALTER TABLE dbo.temp_report_seltec_dap ADD SVNumberCable nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO

SELECT c.name, t.name AS data_type, c.max_length, c.is_nullable
FROM sys.columns c
JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID(N'dbo.temp_report_seltec_dap')
  AND c.name LIKE N'SV%'
ORDER BY c.column_id;
GO
