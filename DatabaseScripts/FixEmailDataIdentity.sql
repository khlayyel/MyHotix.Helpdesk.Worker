-- Fix EmailData.Id to be IDENTITY
USE [HNG.HELPDESK];
GO

-- Vérifier si la colonne Id est déjà IDENTITY
IF COLUMNPROPERTY(OBJECT_ID('EmailData'), 'Id', 'IsIdentity') = 0
BEGIN
    PRINT 'Modification de la colonne Id pour qu''elle soit IDENTITY...';
    
    -- Créer une table temporaire avec la bonne structure
    CREATE TABLE EmailData_Temp (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ExternalId NVARCHAR(500) NOT NULL,
        Subject NVARCHAR(500) NULL,
        Body NVARCHAR(MAX) NULL,
        SenderEmail NVARCHAR(255) NULL,
        SenderName NVARCHAR(255) NULL,
        ReceivedDate DATETIMEOFFSET NOT NULL,
        IsProcessed BIT NOT NULL DEFAULT 0,
        ProcessedDate DATETIME NULL,
        CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
    );
    
    -- Copier les données existantes (si il y en a)
    IF EXISTS (SELECT 1 FROM EmailData)
    BEGIN
        SET IDENTITY_INSERT EmailData_Temp ON;
        
        INSERT INTO EmailData_Temp (Id, ExternalId, Subject, Body, SenderEmail, SenderName, ReceivedDate, IsProcessed, ProcessedDate, CreatedDate)
        SELECT Id, ExternalId, Subject, Body, SenderEmail, SenderName, ReceivedDate, IsProcessed, ProcessedDate, CreatedDate
        FROM EmailData;
        
        SET IDENTITY_INSERT EmailData_Temp OFF;
    END
    
    -- Supprimer l'ancienne table
    DROP TABLE EmailData;
    
    -- Renommer la nouvelle table
    EXEC sp_rename 'EmailData_Temp', 'EmailData';
    
    -- Créer l'index unique sur ExternalId
    CREATE UNIQUE INDEX IX_EmailData_ExternalId ON EmailData(ExternalId);
    
    PRINT 'Colonne Id modifiée avec succès!';
END
ELSE
BEGIN
    PRINT 'La colonne Id est déjà IDENTITY, aucune modification nécessaire.';
END
GO
