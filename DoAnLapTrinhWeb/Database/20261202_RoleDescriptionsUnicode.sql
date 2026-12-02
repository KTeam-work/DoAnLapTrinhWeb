SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Roles')
      AND name = N'description'
      AND system_type_id = TYPE_ID(N'varchar')
)
    ALTER TABLE dbo.Roles ALTER COLUMN description nvarchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;

UPDATE dbo.Roles
SET description = N'Quản trị viên hệ thống'
WHERE role_id = N'R01' AND description = N'Qu?n tr? viên h? th?ng';

UPDATE dbo.Roles
SET description = N'Nhân viên pha chế/thu ngân'
WHERE role_id = N'R02' AND description = N'Nhân viên pha ch?/thu ngân';

COMMIT TRANSACTION;
GO
