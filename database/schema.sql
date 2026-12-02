-- StudioFlow: Creator Studio Operations Manager
CREATE DATABASE IF NOT EXISTS `studioflow_db` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `studioflow_db`;

CREATE TABLE IF NOT EXISTS `Users` (
  `UserId` INT AUTO_INCREMENT PRIMARY KEY,
  `Username` VARCHAR(50) NOT NULL UNIQUE,
  `PasswordHash` VARCHAR(255) NOT NULL,
  `DisplayName` VARCHAR(100) NOT NULL,
  `Role` VARCHAR(20) NOT NULL,
  `IsActive` TINYINT(1) NOT NULL DEFAULT 1,
  `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `LastLoginAt` DATETIME NULL
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `StudioRooms` (
  `RoomId` INT AUTO_INCREMENT PRIMARY KEY,
  `RoomCode` VARCHAR(20) NOT NULL UNIQUE,
  `ZoneName` VARCHAR(50) NOT NULL,
  `StudioType` VARCHAR(20) NOT NULL,
  `OperationalStatus` VARCHAR(20) NOT NULL DEFAULT 'Available',
  `DisplayOrder` INT NOT NULL DEFAULT 0,
  `Notes` VARCHAR(255) NULL,
  `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `StudioClients` (
  `ClientId` INT AUTO_INCREMENT PRIMARY KEY,
  `ClientName` VARCHAR(100) NOT NULL UNIQUE,
  `StudioType` VARCHAR(20) NOT NULL,
  `Notes` VARCHAR(255) NULL,
  `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `UpdatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `StudioRates` (
  `RateId` INT AUTO_INCREMENT PRIMARY KEY,
  `StudioType` VARCHAR(20) NOT NULL,
  `FirstHourRate` DECIMAL(10,2) NOT NULL,
  `AdditionalHourRate` DECIMAL(10,2) NOT NULL,
  `GraceMinutes` INT NOT NULL DEFAULT 10,
  `DailyMaximum` DECIMAL(10,2) NULL,
  `PartialHourPolicy` VARCHAR(20) NOT NULL DEFAULT 'StartedHour',
  `EffectiveFrom` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `IsActive` TINYINT(1) NOT NULL DEFAULT 1,
  `CreatedByUserId` INT NOT NULL,
  CONSTRAINT `FK_StudioRates_Users` FOREIGN KEY (`CreatedByUserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `StudioSessions` (
  `SessionId` INT AUTO_INCREMENT PRIMARY KEY,
  `ClientId` INT NOT NULL,
  `RoomId` INT NOT NULL,
  `StartedAt` DATETIME NOT NULL,
  `EndedAt` DATETIME NULL,
  `SessionStatus` VARCHAR(20) NOT NULL DEFAULT 'Active',
  `RateSnapshot` TEXT NULL,
  `CalculatedCharge` DECIMAL(10,2) NOT NULL DEFAULT 0.00,
  `CreatedByUserId` INT NOT NULL,
  `ClosedByUserId` INT NULL,
  `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  INDEX `IX_StudioSessions_Status` (`SessionStatus`),
  INDEX `IX_StudioSessions_StartedAt` (`StartedAt`),
  INDEX `IX_StudioSessions_EndedAt` (`EndedAt`),
  CONSTRAINT `FK_StudioSessions_Clients` FOREIGN KEY (`ClientId`) REFERENCES `StudioClients` (`ClientId`) ON DELETE RESTRICT,
  CONSTRAINT `FK_StudioSessions_Rooms` FOREIGN KEY (`RoomId`) REFERENCES `StudioRooms` (`RoomId`) ON DELETE RESTRICT,
  CONSTRAINT `FK_StudioSessions_CreatedByUser` FOREIGN KEY (`CreatedByUserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
  CONSTRAINT `FK_StudioSessions_ClosedByUser` FOREIGN KEY (`ClosedByUserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `Payments` (
  `PaymentId` INT AUTO_INCREMENT PRIMARY KEY,
  `TransactionCode` VARCHAR(50) NOT NULL UNIQUE,
  `SessionId` INT NOT NULL,
  `Amount` DECIMAL(10,2) NOT NULL,
  `PaymentMethod` VARCHAR(20) NOT NULL,
  `PaymentStatus` VARCHAR(20) NOT NULL DEFAULT 'Paid',
  `PaidAt` DATETIME NULL,
  `RecordedByUserId` INT NOT NULL,
  `Notes` VARCHAR(255) NULL,
  INDEX `IX_Payments_PaidAt` (`PaidAt`),
  CONSTRAINT `FK_Payments_StudioSessions` FOREIGN KEY (`SessionId`) REFERENCES `StudioSessions` (`SessionId`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Payments_Users` FOREIGN KEY (`RecordedByUserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `AuditLogs` (
  `AuditLogId` INT AUTO_INCREMENT PRIMARY KEY,
  `UserId` INT NULL,
  `Action` VARCHAR(50) NOT NULL,
  `EntityType` VARCHAR(50) NOT NULL,
  `EntityId` INT NULL,
  `OccurredAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `Summary` VARCHAR(500) NOT NULL,
  `BeforeAfterJson` TEXT NULL,
  INDEX `IX_AuditLogs_OccurredAt` (`OccurredAt`),
  CONSTRAINT `FK_AuditLogs_Users` FOREIGN KEY (`UserId`) REFERENCES `Users` (`UserId`) ON DELETE SET NULL
) ENGINE=InnoDB;
