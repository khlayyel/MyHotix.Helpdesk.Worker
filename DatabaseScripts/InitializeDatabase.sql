-- ============================================================================
-- SCRIPT COMPLET DE CRÉATION DE LA BASE DE DONNÉES HELPDESK
-- Ce script crée toutes les tables nécessaires avec le bon schéma
-- ============================================================================

USE HNG.HELPDESK;
GO

PRINT '========================================';
PRINT 'Début de la création/migration du schéma';
PRINT '========================================';

-- ============================================================================
-- 1. TABLE EmailData
-- ============================================================================
PRINT 'Vérification de la table EmailData...';

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmailData]') AND type in (N'U'))
BEGIN
    PRINT 'Création de la table EmailData...';
    
    CREATE TABLE [dbo].[EmailData] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [ExternalId] NVARCHAR(255) NOT NULL UNIQUE,
        [Subject] NVARCHAR(500) NULL,
        [Body] NVARCHAR(MAX) NULL,
        [SenderEmail] NVARCHAR(255) NULL,
        [SenderName] NVARCHAR(255) NULL,
        [ReceivedDate] DATETIME NOT NULL,
        [IsProcessed] BIT NOT NULL DEFAULT 0,
        [ProcessedDate] DATETIME NULL,
        [CreatedDate] DATETIME NOT NULL DEFAULT GETDATE()
    );
    
    CREATE INDEX IX_EmailData_ExternalId ON EmailData(ExternalId);
    CREATE INDEX IX_EmailData_IsProcessed ON EmailData(IsProcessed);
    CREATE INDEX IX_EmailData_ReceivedDate ON EmailData(ReceivedDate);
    
    PRINT 'Table EmailData créée avec succès!';
END
ELSE
BEGIN
    PRINT 'Table EmailData existe déjà, vérification des colonnes...';
    
    -- Ajouter SenderEmail si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'SenderEmail')
    BEGIN
        ALTER TABLE EmailData ADD SenderEmail NVARCHAR(255) NULL;
        PRINT '  - Colonne SenderEmail ajoutée';
        
        -- Migrer depuis Sender si existe
        IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'Sender')
        BEGIN
            UPDATE EmailData SET SenderEmail = Sender WHERE Sender IS NOT NULL;
            PRINT '  - Données migrées de Sender vers SenderEmail';
        END
    END
    
    -- Ajouter SenderName si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'SenderName')
    BEGIN
        ALTER TABLE EmailData ADD SenderName NVARCHAR(255) NULL;
        PRINT '  - Colonne SenderName ajoutée';
    END
    
    -- Ajouter ExternalId si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'ExternalId')
    BEGIN
        ALTER TABLE EmailData ADD ExternalId NVARCHAR(255) NULL;
        PRINT '  - Colonne ExternalId ajoutée';
        
        -- Générer ExternalId depuis Id
        UPDATE EmailData SET ExternalId = 'EMAIL_' + CAST(Id AS NVARCHAR(50)) WHERE ExternalId IS NULL;
        
        -- Rendre NOT NULL
        ALTER TABLE EmailData ALTER COLUMN ExternalId NVARCHAR(255) NOT NULL;
        PRINT '  - ExternalId défini comme NOT NULL';
    END
    
    -- Ajouter CreatedDate si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'CreatedDate')
    BEGIN
        ALTER TABLE EmailData ADD CreatedDate DATETIME NOT NULL DEFAULT GETDATE();
        PRINT '  - Colonne CreatedDate ajoutée';
    END
    
    -- Renommer ProcessedByWorker en IsProcessed si nécessaire
    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'ProcessedByWorker')
    BEGIN
        EXEC sp_rename 'EmailData.ProcessedByWorker', 'IsProcessed', 'COLUMN';
        PRINT '  - Colonne ProcessedByWorker renommée en IsProcessed';
    END
    
    -- Ajouter IsProcessed si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'EmailData' AND COLUMN_NAME = 'IsProcessed')
    BEGIN
        ALTER TABLE EmailData ADD IsProcessed BIT NOT NULL DEFAULT 0;
        PRINT '  - Colonne IsProcessed ajoutée';
    END
    
    PRINT 'Table EmailData mise à jour!';
END

-- ============================================================================
-- 2. Vérifier que HotelContact existe
-- ============================================================================
PRINT 'Vérification de la table HotelContact...';

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[HotelContact]') AND type in (N'U'))
BEGIN
    PRINT 'ATTENTION: La table HotelContact n''existe pas!';
    PRINT 'Création de la table HotelContact...';
    
    CREATE TABLE [dbo].[HotelContact] (
        [HotelContactId] DECIMAL(18,0) IDENTITY(1,1) PRIMARY KEY,
        [HotelId] DECIMAL(18,0) NOT NULL,
        [HotelContactNom] NVARCHAR(100) NULL,
        [HotelContactPrenom] NVARCHAR(100) NULL,
        [HotelContactFonction] NVARCHAR(100) NULL,
        [HotelContactTel] NVARCHAR(50) NULL,
        [HotelContactEmail] NVARCHAR(255) NULL,
        [HotelContactComment] NVARCHAR(500) NULL
    );
    
    CREATE INDEX IX_HotelContact_Email ON HotelContact(HotelContactEmail);
    CREATE INDEX IX_HotelContact_HotelId ON HotelContact(HotelId);
    
    PRINT 'Table HotelContact créée!';
END
ELSE
BEGIN
    PRINT 'Table HotelContact existe déjà.';
END

-- ============================================================================
-- 3. Vérifier que HotelReclamation existe
-- ============================================================================
PRINT 'Vérification de la table HotelReclamation...';

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[HotelReclamation]') AND type in (N'U'))
BEGIN
    PRINT 'ATTENTION: La table HotelReclamation n''existe pas!';
    PRINT 'Création de la table HotelReclamation...';
    
    CREATE TABLE [dbo].[HotelReclamation] (
        [HotelReclamationId] DECIMAL(18,0) IDENTITY(1,1) PRIMARY KEY,
        [HotelId] DECIMAL(18,0) NOT NULL,
        [TypeReclamationId] SMALLINT NULL,
        [OrigineReclamationId] SMALLINT NULL,
        [EtatReclamationId] SMALLINT NULL,
        [HotelReclamationDate] DATETIME NULL,
        [HotelReclamationDetails] NVARCHAR(MAX) NULL,
        [HotelReclamationComment] NVARCHAR(500) NULL,
        [FamilleRecalamation] NVARCHAR(100) NULL,
        [GrhEmpId] DECIMAL(18,0) NULL,
        [HotelReclamationHeure] DATETIME NULL,
        [HotelRecResolveDate] DATETIME NULL,
        [HotelRecResolveHeure] DATETIME NULL,
        [HotelRecResolveSysHeure] DATETIME NULL,
        [HotelRecResolveSysDate] DATETIME NULL,
        [ApplicationId] DECIMAL(18,0) NULL,
        [HotelReclamationDateCreat] DATETIME NULL,
        [HotelReclamationHeureCreat] DATETIME NULL,
        [HotelReclamationFrom] NVARCHAR(255) NULL,
        [HotelReclamationNumSeqYear] INT NULL,
        [HotelReclamationNumSeq] INT NULL,
        [EmailSourceId] NVARCHAR(255) NULL
    );
    
    CREATE INDEX IX_HotelReclamation_HotelId ON HotelReclamation(HotelId);
    CREATE INDEX IX_HotelReclamation_EmailSourceId ON HotelReclamation(EmailSourceId);
    CREATE INDEX IX_HotelReclamation_From ON HotelReclamation(HotelReclamationFrom);
    
    PRINT 'Table HotelReclamation créée!';
END
ELSE
BEGIN
    PRINT 'Table HotelReclamation existe déjà.';
    
    -- Ajouter EmailSourceId si manquant
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                   WHERE TABLE_NAME = 'HotelReclamation' AND COLUMN_NAME = 'EmailSourceId')
    BEGIN
        ALTER TABLE HotelReclamation ADD EmailSourceId NVARCHAR(255) NULL;
        PRINT '  - Colonne EmailSourceId ajoutée à HotelReclamation';
    END
END

PRINT '========================================';
PRINT 'Migration terminée avec succès!';
PRINT '========================================';
GO

-- Afficher le résumé
PRINT '';
PRINT 'RÉSUMÉ DES TABLES:';
PRINT '==================';

SELECT 
    t.name AS TableName,
    COUNT(c.column_id) AS ColumnCount
FROM sys.tables t
LEFT JOIN sys.columns c ON t.object_id = c.object_id
WHERE t.name IN ('EmailData', 'HotelContact', 'HotelReclamation')
GROUP BY t.name
ORDER BY t.name;

PRINT '';
PRINT 'Script terminé!';
GO
