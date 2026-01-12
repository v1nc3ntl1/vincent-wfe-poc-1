
USE [workflowenginedb1]
GO

/****** Object:  Table [dbo].[Tenant]    Script Date: 9/1/2026 2:46:48 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Tenant](
	[TenantId] [uniqueidentifier] NOT NULL,
	[TenantName] [nvarchar](100) NOT NULL,
 CONSTRAINT [PK_Tenant] PRIMARY KEY CLUSTERED 
(
	[TenantId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

USE [workflowenginedb1]
GO

/****** Object:  Table [dbo].[TenantWorkflowScheme]    Script Date: 11/1/2026 9:30:53 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TenantWorkflowScheme](
	[Id] [uniqueidentifier] NOT NULL,
	[TenantId] [uniqueidentifier] NOT NULL,
	[SchemeCode] [nvarchar](256) NOT NULL,
 CONSTRAINT [PK_TenantWorkflowScheme] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[TenantWorkflowScheme]  WITH CHECK ADD  CONSTRAINT [FK_TenantWorkflowScheme_Tenant] FOREIGN KEY([SchemeCode])
REFERENCES [dbo].[WorkflowScheme] ([Code])
GO

ALTER TABLE [dbo].[TenantWorkflowScheme] CHECK CONSTRAINT [FK_TenantWorkflowScheme_Tenant]
GO

ALTER TABLE [dbo].[TenantWorkflowScheme]  WITH CHECK ADD  CONSTRAINT [FK_TenantWorkflowScheme_Tenant1] FOREIGN KEY([TenantId])
REFERENCES [dbo].[Tenant] ([TenantId])
GO

ALTER TABLE [dbo].[TenantWorkflowScheme] CHECK CONSTRAINT [FK_TenantWorkflowScheme_Tenant1]
GO



USE [workflowenginedb1]
GO

/****** Object:  Table [dbo].[TenantEmployee]    Script Date: 9/1/2026 2:47:28 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TenantEmployee](
	[Id] [uniqueidentifier] NOT NULL,
	[EmployeeId] [uniqueidentifier] NOT NULL,
	[TenantId] [uniqueidentifier] NOT NULL,
 CONSTRAINT [PK_WorkflowTenantEmployee] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[TenantEmployee]  WITH CHECK ADD  CONSTRAINT [FK_TenantEmployee_Tenant] FOREIGN KEY([TenantId])
REFERENCES [dbo].[Tenant] ([TenantId])
GO

ALTER TABLE [dbo].[TenantEmployee] CHECK CONSTRAINT [FK_TenantEmployee_Tenant]
GO

ALTER TABLE [dbo].[TenantEmployee]  WITH CHECK ADD  CONSTRAINT [FK_WorkflowTenantEmployee_Employee] FOREIGN KEY([EmployeeId])
REFERENCES [dbo].[Employee] ([Id])
GO

ALTER TABLE [dbo].[TenantEmployee] CHECK CONSTRAINT [FK_WorkflowTenantEmployee_Employee]
GO


USE [workflowenginedb1]
GO

INSERT INTO [dbo].[Tenant]
           ([TenantId]
           ,[TenantName])
     VALUES
           ('79B549F6-7F7A-429D-B147-5BA189505BCE'
           ,'Tenant1')
GO


USE [workflowenginedb1]
GO

INSERT INTO [dbo].[Employee]
           ([Id]
           ,[Name]
           ,[StructDivisionId]
           ,[IsHead])
     VALUES
           ('5B39BBCB-0237-4B3E-9FC6-E9E399147A88'
           ,'Henry'
           ,'72D461B2-234B-40D6-B410-B261964BA291'
           ,0)
GO


USE [workflowenginedb1]
GO

INSERT INTO [dbo].[TenantEmployee]
           ([Id]
           ,[EmployeeId]
           ,[TenantId])
     VALUES
           ('D7012615-43BB-4679-9839-DF61A6F6D7B2'
           ,'5B39BBCB-0237-4B3E-9FC6-E9E399147A88'
           ,'79B549F6-7F7A-429D-B147-5BA189505BCE')
GO


USE [workflowenginedb1]
GO

INSERT INTO [dbo].[TenantWorkflowScheme]
           ([Id]
           ,[TenantId]
           ,[SchemeCode])
     VALUES
           ('1785A3B0-6658-4003-A4B4-3A9644B8ACCF'
           ,'79B549F6-7F7A-429D-B147-5BA189505BCE'
           ,'SimpleWF')
GO

