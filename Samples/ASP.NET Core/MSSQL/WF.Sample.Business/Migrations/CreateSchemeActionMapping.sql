-- Create table to store scheme-specific action mappings
CREATE TABLE [dbo].[SchemeActionMapping](
    [Id] [uniqueidentifier] NOT NULL PRIMARY KEY DEFAULT NEWID(),
    [SchemeCode] [nvarchar](256) NOT NULL,
    [ActionName] [nvarchar](256) NOT NULL,
    [IsEnabled] [bit] NOT NULL DEFAULT 1,
    [CreatedDate] [datetime] NOT NULL DEFAULT GETDATE(),
    [ModifiedDate] [datetime] NULL,
    CONSTRAINT [UK_SchemeActionMapping] UNIQUE NONCLUSTERED ([SchemeCode], [ActionName])
);

-- Create index for faster lookups
CREATE NONCLUSTERED INDEX [IX_SchemeActionMapping_SchemeCode] 
ON [dbo].[SchemeActionMapping] ([SchemeCode]) 
INCLUDE ([ActionName], [IsEnabled]);

GO

-- Insert sample data for SimpleWF
INSERT INTO [dbo].[SchemeActionMapping] ([SchemeCode], [ActionName], [IsEnabled])
VALUES 
    ('SimpleWF', 'MyAction', 1),
    ('SimpleWF', 'MyAsyncAction', 1),
    ('SimpleWF', 'ParamSetAction', 1),
    ('SimpleWF', 'CollectCustomFields', 1);

-- Insert sample data for ApprovalWF (if you have this scheme)
INSERT INTO [dbo].[SchemeActionMapping] ([SchemeCode], [ActionName], [IsEnabled])
VALUES 
    ('ApprovalWF', 'MyAsyncAction', 1),
    ('ApprovalWF', 'CollectCustomFields', 1);

-- Insert sample data for InvoiceWF (if you have this scheme)
INSERT INTO [dbo].[SchemeActionMapping] ([SchemeCode], [ActionName], [IsEnabled])
VALUES 
    ('InvoiceWF', 'MyAction', 1),
    ('InvoiceWF', 'ParamSetAction', 1);

GO

-- Optional: Create a view to see the mappings easily
CREATE VIEW [dbo].[vw_SchemeActionMapping]
AS
SELECT 
    SchemeCode,
    ActionName,
    IsEnabled,
    CreatedDate,
    ModifiedDate
FROM [dbo].[SchemeActionMapping]
WHERE IsEnabled = 1;

GO
