-- Использование master для создания базы данных
USE master;
GO

-- Удаление базы данных, если она уже существует, для чистого создания
IF DB_ID('Cadastral') IS NOT NULL
BEGIN
    -- Принудительное закрытие всех подключений к БД
    ALTER DATABASE Cadastral SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    -- Удаление БД
    DROP DATABASE Cadastral;
END
GO

-- Создание базы данных
CREATE DATABASE Cadastral;
GO

-- Переключение на созданную базу данных
USE Cadastral;
GO

-- 1. Таблица пользователей (для окна авторизации)
-- На основе LoginWindow.xaml.cs, которое ищет Users (Username, PasswordHash)
CREATE TABLE Users (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(100) NOT NULL UNIQUE,
    -- ВНИМАНИЕ: Код в LoginWindow.xaml.cs сравнивает сырой пароль с этим полем.
    -- В реальном приложении здесь должен храниться ХЭШ.
    PasswordHash NVARCHAR(256) NOT NULL,
    Role NVARCHAR(50) NULL -- На основе User.cs
);
GO

-- 2. Справочник: Регионы (Region)
CREATE TABLE Region (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    Code NVARCHAR(20) NULL
);
GO

-- 3. Справочник: Типы недвижимости (RealEstateType)
CREATE TABLE RealEstateType (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL
);
GO

-- 4. Справочник: Типы документов (DocumentType)
CREATE TABLE DocumentType (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL
);
GO

-- 5. Справочник: Параметры оценки (ValuationParameter)
CREATE TABLE ValuationParameter (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    DataType NVARCHAR(50) NOT NULL -- 'Number', 'String', 'Date' и т.д.
);
GO

-- 6. Основная таблица: Объект недвижимости (RealEstateObject)
-- Зависит от Region и RealEstateType
CREATE TABLE RealEstateObject (
    Id INT PRIMARY KEY IDENTITY(1,1),
    CadastralNumber NVARCHAR(50) NOT NULL,
    Address NVARCHAR(255) NOT NULL,
    RegionId INT NOT NULL,
    TypeId INT NOT NULL,
    TotalArea DECIMAL(18, 2) NOT NULL,
    ConstructionYear INT NULL,
    PhysicalWear DECIMAL(5, 2) NULL,
    
    -- Внешние ключи
    CONSTRAINT FK_RealEstateObject_Region FOREIGN KEY (RegionId) REFERENCES Region(Id),
    CONSTRAINT FK_RealEstateObject_Type FOREIGN KEY (TypeId) REFERENCES RealEstateType(Id)
);
GO

-- 7. Таблица: Документ (Document)
-- Зависит от RealEstateObject и DocumentType
CREATE TABLE Document (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ObjectId INT NOT NULL,
    TypeId INT NOT NULL,
    DocumentNumber NVARCHAR(50) NOT NULL,
    IssueDate DATE NOT NULL,
    
    -- Внешние ключи
    -- ON DELETE CASCADE: При удалении объекта недвижимости, удаляются все связанные документы
    CONSTRAINT FK_Document_RealEstateObject FOREIGN KEY (ObjectId) REFERENCES RealEstateObject(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Document_DocumentType FOREIGN KEY (TypeId) REFERENCES DocumentType(Id)
);
GO

-- 8. Таблица: Оценка (Valuation)
-- Зависит от RealEstateObject
CREATE TABLE Valuation (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ObjectId INT NOT NULL,
    ValuationDate DATE NOT NULL,
    CadastralValue DECIMAL(18, 2) NOT NULL,
    ValuationMethod NVARCHAR(100) NOT NULL,
    
    -- Внешний ключ
    -- ON DELETE CASCADE: При удалении объекта недвижимости, удаляются все связанные оценки
    CONSTRAINT FK_Valuation_RealEstateObject FOREIGN KEY (ObjectId) REFERENCES RealEstateObject(Id) ON DELETE CASCADE
);
GO

-- 9. Связующая таблица: Параметры оценки объекта (ValuationParameterLink)
-- Зависит от Valuation и ValuationParameter
CREATE TABLE ValuationParameterLink (
    ValuationId INT NOT NULL,
    ParameterId INT NOT NULL,
    ParameterValue NVARCHAR(255) NULL,
    
    -- Составной первичный ключ
    PRIMARY KEY (ValuationId, ParameterId),
    
    -- Внешние ключи
    -- ON DELETE CASCADE: При удалении оценки, удаляются все связанные с ней значения параметров
    CONSTRAINT FK_ValuationLink_Valuation FOREIGN KEY (ValuationId) REFERENCES Valuation(Id) ON DELETE CASCADE,
    -- ON DELETE CASCADE: При удалении параметра из справочника, удаляются все его использования
    CONSTRAINT FK_ValuationLink_Parameter FOREIGN KEY (ParameterId) REFERENCES ValuationParameter(Id) ON DELETE CASCADE
);
GO

PRINT 'База данных "Cadastral" и все таблицы успешно созданы.';
GO