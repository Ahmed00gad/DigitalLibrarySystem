IF DB_ID(N'DigitalLibrarySystem') IS NULL CREATE DATABASE DigitalLibrarySystem;
GO
USE DigitalLibrarySystem;
GO

        IF OBJECT_ID(N'Books', N'U') IS NULL CREATE TABLE Books (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Title NVARCHAR(300) NOT NULL,
            Author NVARCHAR(200) NOT NULL,
            ISBN NVARCHAR(50) NULL,
            Category NVARCHAR(150) NOT NULL,
            PublicationYear INT NOT NULL,
            TotalCopies INT NOT NULL,
            CopiesAvailable INT NOT NULL,
            LocationRack NVARCHAR(100),
            Description NVARCHAR(MAX),
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF OBJECT_ID(N'Members', N'U') IS NULL CREATE TABLE Members (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            FullName NVARCHAR(200) NOT NULL,
            Email NVARCHAR(254) NOT NULL UNIQUE,
            PhoneNumber NVARCHAR(50),
            MembershipType NVARCHAR(50) NOT NULL,
            MembershipDate DATE NOT NULL,
            MaxBorrowLimit INT NOT NULL,
            IsActive INT NOT NULL DEFAULT 1,
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF OBJECT_ID(N'Loans', N'U') IS NULL CREATE TABLE Loans (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            BookId INT NOT NULL,
            MemberId INT NOT NULL,
            BorrowDate DATE NOT NULL,
            DueDate DATE NOT NULL,
            ReturnDate DATE,
            FineAmount DECIMAL(18,2) NOT NULL DEFAULT 0.0,
            FinePaid INT NOT NULL DEFAULT 0,
            IsReturned INT NOT NULL DEFAULT 0,
            Notes NVARCHAR(MAX),
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7),
            FOREIGN KEY (BookId) REFERENCES Books(Id),
            FOREIGN KEY (MemberId) REFERENCES Members(Id)
        );

        IF OBJECT_ID(N'Settings', N'U') IS NULL CREATE TABLE Settings (
            [Key] NVARCHAR(100) PRIMARY KEY,
            [Value] NVARCHAR(500) NOT NULL
        );

        IF OBJECT_ID(N'Users', N'U') IS NULL CREATE TABLE Users (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Username NVARCHAR(100) NOT NULL UNIQUE,
            PasswordHash NVARCHAR(128) NOT NULL,
            FullName NVARCHAR(200) NOT NULL,
            Role NVARCHAR(50) NOT NULL,
            IsActive INT NOT NULL DEFAULT 1,
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Books_ISBN' AND object_id=OBJECT_ID(N'Books')) CREATE INDEX IX_Books_ISBN ON Books(ISBN);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Books_Category' AND object_id=OBJECT_ID(N'Books')) CREATE INDEX IX_Books_Category ON Books(Category);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Members_Email' AND object_id=OBJECT_ID(N'Members')) CREATE INDEX IX_Members_Email ON Members(Email);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_BookId' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_BookId ON Loans(BookId);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_MemberId' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_MemberId ON Loans(MemberId);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_Status' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_Status ON Loans(IsReturned, DueDate);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Users_Username' AND object_id=OBJECT_ID(N'Users')) CREATE INDEX IX_Users_Username ON Users(Username);
        
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Books_ISBN' AND object_id=OBJECT_ID(N'Books')) CREATE UNIQUE INDEX UX_Books_ISBN ON Books(ISBN) WHERE ISBN IS NOT NULL;

GO
-- Initial sample data and demo accounts are inserted by DatabaseInitializer on first application launch.
