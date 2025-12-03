-- ============================================
-- ICT Inventory System - MySQL Database Schema
-- ============================================
-- This script creates all tables for the ICT Inventory System
-- Compatible with XAMPP MySQL/MariaDB

-- Create Database
CREATE DATABASE IF NOT EXISTS `ict_inventory_db` 
CHARACTER SET utf8mb4 
COLLATE utf8mb4_unicode_ci;

USE `ict_inventory_db`;

-- ============================================
-- Table: users
-- ============================================
CREATE TABLE IF NOT EXISTS `users` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `Email` VARCHAR(255) NOT NULL UNIQUE,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `Role` VARCHAR(50) NOT NULL DEFAULT 'user',
    `Status` VARCHAR(50) NOT NULL DEFAULT 'pending',
    `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `ApprovedAt` DATETIME NULL,
    `LastLoginAt` DATETIME NULL,
    `Nickname` VARCHAR(255) NULL,
    `ProfilePictureUrl` TEXT NULL,
    INDEX `idx_email` (`Email`),
    INDEX `idx_status` (`Status`),
    INDEX `idx_role` (`Role`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: products
-- ============================================
CREATE TABLE IF NOT EXISTS `products` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `Name` VARCHAR(255) NOT NULL,
    `Description` TEXT NULL,
    `Category` VARCHAR(100) NOT NULL,
    `Quantity` INT NOT NULL DEFAULT 0,
    `ImageUrl` TEXT NULL,
    `QrUrl` TEXT NULL,
    `QrData` TEXT NULL,
    `Status` VARCHAR(50) NOT NULL DEFAULT 'available',
    `LastUpdatedBy` VARCHAR(255) NULL,
    `LastUpdatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    INDEX `idx_category` (`Category`),
    INDEX `idx_status` (`Status`),
    INDEX `idx_name` (`Name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: borrowRequests
-- ============================================
CREATE TABLE IF NOT EXISTS `borrowRequests` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `ProductId` VARCHAR(255) NOT NULL,
    `ProductName` VARCHAR(255) NOT NULL,
    `UserId` VARCHAR(255) NOT NULL,
    `UserEmail` VARCHAR(255) NOT NULL,
    `Status` VARCHAR(50) NOT NULL DEFAULT 'pending',
    `Reason` TEXT NULL,
    `RequestedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `ProcessedAt` DATETIME NULL,
    `ProcessedBy` VARCHAR(255) NULL,
    `RejectionReason` TEXT NULL,
    INDEX `idx_product_id` (`ProductId`),
    INDEX `idx_user_id` (`UserId`),
    INDEX `idx_status` (`Status`),
    INDEX `idx_requested_at` (`RequestedAt`),
    FOREIGN KEY (`ProductId`) REFERENCES `products`(`Id`) ON DELETE CASCADE,
    FOREIGN KEY (`UserId`) REFERENCES `users`(`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: loginHistory
-- ============================================
CREATE TABLE IF NOT EXISTS `loginHistory` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `UserId` VARCHAR(255) NOT NULL,
    `Email` VARCHAR(255) NOT NULL,
    `Timestamp` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `IpAddress` VARCHAR(50) NOT NULL,
    INDEX `idx_user_id` (`UserId`),
    INDEX `idx_email` (`Email`),
    INDEX `idx_timestamp` (`Timestamp`),
    FOREIGN KEY (`UserId`) REFERENCES `users`(`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: adminMessages
-- ============================================
CREATE TABLE IF NOT EXISTS `adminMessages` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `UserId` VARCHAR(255) NOT NULL,
    `UserEmail` VARCHAR(255) NOT NULL,
    `UserName` VARCHAR(255) NOT NULL,
    `Subject` VARCHAR(255) NOT NULL,
    `Message` TEXT NOT NULL,
    `Status` VARCHAR(50) NOT NULL DEFAULT 'unread',
    `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `ReadAt` DATETIME NULL,
    INDEX `idx_user_id` (`UserId`),
    INDEX `idx_status` (`Status`),
    INDEX `idx_created_at` (`CreatedAt`),
    FOREIGN KEY (`UserId`) REFERENCES `users`(`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: auditLogs
-- ============================================
CREATE TABLE IF NOT EXISTS `auditLogs` (
    `Id` VARCHAR(255) NOT NULL PRIMARY KEY,
    `ActorId` VARCHAR(255) NOT NULL,
    `ActionType` VARCHAR(100) NOT NULL,
    `TargetCollection` VARCHAR(100) NOT NULL,
    `TargetId` VARCHAR(255) NOT NULL,
    `Diff` JSON NULL,
    `Timestamp` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX `idx_actor_id` (`ActorId`),
    INDEX `idx_action_type` (`ActionType`),
    INDEX `idx_target_collection` (`TargetCollection`),
    INDEX `idx_timestamp` (`Timestamp`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Table: otpChallenges
-- ============================================
CREATE TABLE IF NOT EXISTS `otpChallenges` (
    `Email` VARCHAR(255) NOT NULL PRIMARY KEY,
    `CodeHash` VARCHAR(255) NOT NULL,
    `ExpiresAt` DATETIME NOT NULL,
    `RememberFor30Days` BOOLEAN NOT NULL DEFAULT FALSE,
    `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX `idx_expires_at` (`ExpiresAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================
-- Sample Data (Optional - for testing)
-- ============================================

-- Insert sample admin user (password: admin123 - change this!)
-- Password hash for 'admin123' using BCrypt
INSERT IGNORE INTO `users` (`Id`, `Email`, `PasswordHash`, `Role`, `Status`, `CreatedAt`, `ApprovedAt`) 
VALUES 
('admin-001', 'admin@ictinventory.local', '$2a$11$KIXxXxXxXxXxXxXxXxXxO', 'admin', 'approved', NOW(), NOW());

-- ============================================
-- Views (Optional - for easier queries)
-- ============================================

-- View: Active Users
CREATE OR REPLACE VIEW `vw_active_users` AS
SELECT 
    `Id`,
    `Email`,
    `Role`,
    `Status`,
    `Nickname`,
    `CreatedAt`,
    `LastLoginAt`
FROM `users`
WHERE `Status` = 'approved';

-- View: Pending Borrow Requests
CREATE OR REPLACE VIEW `vw_pending_borrow_requests` AS
SELECT 
    br.`Id`,
    br.`ProductId`,
    br.`ProductName`,
    br.`UserId`,
    br.`UserEmail`,
    br.`Reason`,
    br.`RequestedAt`,
    u.`Nickname` AS `UserNickname`,
    p.`Quantity` AS `ProductQuantity`,
    p.`Status` AS `ProductStatus`
FROM `borrowRequests` br
LEFT JOIN `users` u ON br.`UserId` = u.`Id`
LEFT JOIN `products` p ON br.`ProductId` = p.`Id`
WHERE br.`Status` = 'pending';

-- View: Unread Admin Messages
CREATE OR REPLACE VIEW `vw_unread_admin_messages` AS
SELECT 
    `Id`,
    `UserId`,
    `UserEmail`,
    `UserName`,
    `Subject`,
    `Message`,
    `CreatedAt`
FROM `adminMessages`
WHERE `Status` = 'unread'
ORDER BY `CreatedAt` DESC;

-- ============================================
-- End of Schema
-- ============================================


















