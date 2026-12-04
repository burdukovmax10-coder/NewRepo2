/* =====================================================================
   База данных для приложения «Управление кредитными картами»

   Как выполнить:
   1. Откройте SQL Server Management Studio (SSMS).
   2. Подключитесь к своему серверу.
   3. File -> Open -> File... -> выберите этот файл setup.sql.
   4. Нажмите Execute (F5).

   Скрипт можно запускать повторно: он не создаёт объекты заново,
   если они уже существуют, и не дублирует тестовые данные.
   ===================================================================== */

IF DB_ID(N'CreditCardsDb') IS NULL
BEGIN
    CREATE DATABASE CreditCardsDb;
END
GO

USE CreditCardsDb;
GO

/* ------------------------- Таблица карт ------------------------- */
IF OBJECT_ID(N'dbo.Cards', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cards
    (
        Id         INT IDENTITY(1,1) NOT NULL,
        CardNumber NVARCHAR(19)  NOT NULL,   -- 16 цифр без пробелов
        BankName   NVARCHAR(100) NOT NULL,
        HolderName NVARCHAR(100) NOT NULL,
        ExpiryDate NVARCHAR(5)   NOT NULL,   -- ММ/ГГ
        Balance    DECIMAL(18,2) NOT NULL CONSTRAINT DF_Cards_Balance DEFAULT (0),
        Status     NVARCHAR(20)  NOT NULL CONSTRAINT DF_Cards_Status DEFAULT (N'Активна'),
        CreatedAt  DATETIME2     NOT NULL CONSTRAINT DF_Cards_CreatedAt DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_Cards PRIMARY KEY (Id),
        CONSTRAINT UQ_Cards_CardNumber UNIQUE (CardNumber)
    );
END
GO

/* ---------------------- Таблица операций ----------------------- */
IF OBJECT_ID(N'dbo.Operations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Operations
    (
        Id      INT IDENTITY(1,1) NOT NULL,
        CardId  INT           NOT NULL,
        OpType  NVARCHAR(20)  NOT NULL,   -- Пополнение / Списание
        Amount  DECIMAL(18,2) NOT NULL,
        Comment NVARCHAR(200) NULL,
        OpDate  DATETIME2     NOT NULL CONSTRAINT DF_Operations_OpDate DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_Operations PRIMARY KEY (Id),
        CONSTRAINT FK_Operations_Cards
            FOREIGN KEY (CardId) REFERENCES dbo.Cards (Id)
            ON DELETE CASCADE
    );
END
GO

/* ------------------------ Тестовые данные ---------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Cards)
BEGIN
    INSERT INTO dbo.Cards (CardNumber, BankName, HolderName, ExpiryDate, Balance, Status)
    VALUES
        (N'4276380012345678', N'Сбербанк',   N'Иванов Иван Иванович',   N'12/27', 125000.00, N'Активна'),
        (N'5536913876543210', N'Т-Банк',     N'Иванов Иван Иванович',   N'09/26',  48250.50, N'Активна'),
        (N'2200701055554444', N'Альфа-Банк', N'Петрова Анна Сергеевна', N'03/28',      0.00, N'Заблокирована'),
        (N'5469120099998888', N'ВТБ',        N'Иванов Иван Иванович',   N'01/25',  15300.00, N'Просрочена');
END
GO

PRINT N'Готово: база CreditCardsDb создана, таблицы Cards и Operations на месте.';
GO

-- Проверка:
-- SELECT * FROM dbo.Cards;
-- SELECT * FROM dbo.Operations;
