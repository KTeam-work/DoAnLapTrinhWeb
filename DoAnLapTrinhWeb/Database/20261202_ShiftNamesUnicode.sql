SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Shifts') AND name = N'shift_name' AND system_type_id = TYPE_ID(N'varchar')
)
BEGIN
    ALTER TABLE dbo.Shifts DROP CONSTRAINT UQ__Shifts__0775CBB18749A9A3;
    ALTER TABLE dbo.Shifts ALTER COLUMN shift_name nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
    ALTER TABLE dbo.Shifts ADD CONSTRAINT UQ__Shifts__0775CBB18749A9A3 UNIQUE NONCLUSTERED (shift_name);
END;

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Shifts') AND name = N'description' AND system_type_id = TYPE_ID(N'varchar')
)
    ALTER TABLE dbo.Shifts ALTER COLUMN description nvarchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;

UPDATE dbo.Shifts
SET shift_name = N'Ca Chiều'
WHERE shift_id = N'SH02' AND shift_name = N'Ca Chi?u';

UPDATE dbo.Shifts
SET description = N'Ca làm việc buổi sáng'
WHERE shift_id = N'SH01' AND description = N'Ca làm vi?c bu?i sáng';

UPDATE dbo.Shifts
SET description = N'Ca làm việc buổi chiều tối'
WHERE shift_id = N'SH02' AND description = N'Ca làm vi?c bu?i chi?u t?i';

COMMIT TRANSACTION;
GO
