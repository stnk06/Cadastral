/*
 * =================================================================
 * ==       СКРИПТ ДЛЯ ПОЛНОЙ ОЧИСТКИ ВСЕХ ДАННЫХ                 ==
 * ==   ВНИМАНИЕ: Этот скрипт удалит ВСЕ записи из ВСЕХ таблиц.   ==
 * ==           Сами таблицы и структура БД останутся.           ==
 * =================================================================
 */

USE Cadastral;
GO

PRINT 'Отключение всех внешних ключей...';
-- Отключаем проверку ВСЕХ внешних ключей в базе данных
EXEC sp_MSforeachtable 'ALTER TABLE ? NOCHECK CONSTRAINT ALL';
GO

PRINT 'Удаление данных из таблиц...';

-- Удаляем данные из всех таблиц
-- (Порядок не важен, так как ключи отключены, но для ясности идем от дочерних к родительским)
DELETE FROM ValuationParameterLink;
DELETE FROM Valuation;
DELETE FROM Document;
DELETE FROM RealEstateObject;
DELETE FROM ValuationParameter;
DELETE FROM DocumentType;
DELETE FROM RealEstateType;
DELETE FROM Region;
DELETE FROM Users;
GO

PRINT 'Сброс счетчиков IDENTITY...';

-- Сбрасываем счетчики IDENTITY (ID) для каждой таблицы, чтобы новые записи начинались с 1
-- (ValuationParameterLink не имеет IDENTITY, так как у нее составной ключ)
DBCC CHECKIDENT ('Valuation', RESEED, 0);
DBCC CHECKIDENT ('Document', RESEED, 0);
DBCC CHECKIDENT ('RealEstateObject', RESEED, 0);
DBCC CHECKIDENT ('ValuationParameter', RESEED, 0);
DBCC CHECKIDENT ('DocumentType', RESEED, 0);
DBCC CHECKIDENT ('RealEstateType', RESEED, 0);
DBCC CHECKIDENT ('Region', RESEED, 0);
DBCC CHECKIDENT ('Users', RESEED, 0);
GO

PRINT 'Включение всех внешних ключей...';
-- Включаем обратно проверку ВСЕХ внешних ключей
EXEC sp_MSforeachtable 'ALTER TABLE ? WITH CHECK CHECK CONSTRAINT ALL';
GO

PRINT '== ОЧИСТКА ЗАВЕРШЕНА ==';
PRINT 'Все данные из базы "Cadastral" были удалены. Структура таблиц сохранена.';
GO