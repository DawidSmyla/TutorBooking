using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TutorBooking.Mvc.Data;

#nullable disable

namespace TutorBooking.Mvc.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260613000000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
CREATE TABLE `AspNetRoles` (
  `Id` varchar(255) NOT NULL,
  `Name` varchar(256) NULL,
  `NormalizedName` varchar(256) NULL,
  `ConcurrencyStamp` longtext NULL,
  PRIMARY KEY (`Id`)
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetUsers` (
  `Id` varchar(255) NOT NULL,
  `FullName` varchar(100) NOT NULL,
  `RegisteredAt` datetime(6) NOT NULL,
  `UserName` varchar(256) NULL,
  `NormalizedUserName` varchar(256) NULL,
  `Email` varchar(256) NULL,
  `NormalizedEmail` varchar(256) NULL,
  `EmailConfirmed` tinyint(1) NOT NULL,
  `PasswordHash` longtext NULL,
  `SecurityStamp` longtext NULL,
  `ConcurrencyStamp` longtext NULL,
  `PhoneNumber` longtext NULL,
  `PhoneNumberConfirmed` tinyint(1) NOT NULL,
  `TwoFactorEnabled` tinyint(1) NOT NULL,
  `LockoutEnd` datetime(6) NULL,
  `LockoutEnabled` tinyint(1) NOT NULL,
  `AccessFailedCount` int NOT NULL,
  PRIMARY KEY (`Id`)
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetRoleClaims` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `RoleId` varchar(255) NOT NULL,
  `ClaimType` longtext NULL,
  `ClaimValue` longtext NULL,
  PRIMARY KEY (`Id`),
  CONSTRAINT `FK_AspNetRoleClaims_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetUserClaims` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `UserId` varchar(255) NOT NULL,
  `ClaimType` longtext NULL,
  `ClaimValue` longtext NULL,
  PRIMARY KEY (`Id`),
  CONSTRAINT `FK_AspNetUserClaims_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetUserLogins` (
  `LoginProvider` varchar(255) NOT NULL,
  `ProviderKey` varchar(255) NOT NULL,
  `ProviderDisplayName` longtext NULL,
  `UserId` varchar(255) NOT NULL,
  PRIMARY KEY (`LoginProvider`, `ProviderKey`),
  CONSTRAINT `FK_AspNetUserLogins_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetUserRoles` (
  `UserId` varchar(255) NOT NULL,
  `RoleId` varchar(255) NOT NULL,
  PRIMARY KEY (`UserId`, `RoleId`),
  CONSTRAINT `FK_AspNetUserRoles_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_AspNetUserRoles_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `AspNetUserTokens` (
  `UserId` varchar(255) NOT NULL,
  `LoginProvider` varchar(255) NOT NULL,
  `Name` varchar(255) NOT NULL,
  `Value` longtext NULL,
  PRIMARY KEY (`UserId`, `LoginProvider`, `Name`),
  CONSTRAINT `FK_AspNetUserTokens_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `Subjects` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(80) NOT NULL,
  `Description` varchar(500) NOT NULL,
  `IconCss` varchar(80) NOT NULL,
  PRIMARY KEY (`Id`)
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `Tutors` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `FullName` varchar(120) NOT NULL,
  `PhotoUrl` varchar(500) NOT NULL,
  `Bio` varchar(1000) NOT NULL,
  `Email` varchar(256) NULL,
  `YearsExperience` int NOT NULL,
  `HourlyRate` decimal(10,2) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`)
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `TutorSubjects` (
  `TutorId` int NOT NULL,
  `SubjectId` int NOT NULL,
  `LevelName` varchar(80) NOT NULL,
  PRIMARY KEY (`TutorId`, `SubjectId`),
  CONSTRAINT `FK_TutorSubjects_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_TutorSubjects_Tutors_TutorId` FOREIGN KEY (`TutorId`) REFERENCES `Tutors` (`Id`) ON DELETE CASCADE
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `Services` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(120) NOT NULL,
  `Description` varchar(1200) NOT NULL,
  `Price` decimal(10,2) NOT NULL,
  `DurationMinutes` int NOT NULL,
  `TutorId` int NOT NULL,
  `SubjectId` int NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  CONSTRAINT `FK_Services_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Services_Tutors_TutorId` FOREIGN KEY (`TutorId`) REFERENCES `Tutors` (`Id`) ON DELETE RESTRICT
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `TutorAvailabilities` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `TutorId` int NOT NULL,
  `ServiceId` int NOT NULL,
  `StartAt` datetime(6) NOT NULL,
  `EndAt` datetime(6) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `IsBooked` tinyint(1) NOT NULL,
  PRIMARY KEY (`Id`),
  CONSTRAINT `FK_TutorAvailabilities_Services_ServiceId` FOREIGN KEY (`ServiceId`) REFERENCES `Services` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_TutorAvailabilities_Tutors_TutorId` FOREIGN KEY (`TutorId`) REFERENCES `Tutors` (`Id`) ON DELETE RESTRICT
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("""
CREATE TABLE `Reservations` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `UserId` varchar(255) NOT NULL,
  `ServiceId` int NOT NULL,
  `AvailabilityId` int NOT NULL,
  `Notes` varchar(500) NULL,
  `Status` varchar(20) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) NULL,
  PRIMARY KEY (`Id`),
  CONSTRAINT `FK_Reservations_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_Reservations_Services_ServiceId` FOREIGN KEY (`ServiceId`) REFERENCES `Services` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Reservations_TutorAvailabilities_AvailabilityId` FOREIGN KEY (`AvailabilityId`) REFERENCES `TutorAvailabilities` (`Id`) ON DELETE RESTRICT
) DEFAULT CHARSET=utf8mb4;
""");

        migrationBuilder.Sql("CREATE UNIQUE INDEX `RoleNameIndex` ON `AspNetRoles` (`NormalizedName`);");
        migrationBuilder.Sql("CREATE INDEX `IX_AspNetRoleClaims_RoleId` ON `AspNetRoleClaims` (`RoleId`);");
        migrationBuilder.Sql("CREATE INDEX `EmailIndex` ON `AspNetUsers` (`NormalizedEmail`);");
        migrationBuilder.Sql("CREATE UNIQUE INDEX `UserNameIndex` ON `AspNetUsers` (`NormalizedUserName`);");
        migrationBuilder.Sql("CREATE INDEX `IX_AspNetUserClaims_UserId` ON `AspNetUserClaims` (`UserId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_AspNetUserLogins_UserId` ON `AspNetUserLogins` (`UserId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_AspNetUserRoles_RoleId` ON `AspNetUserRoles` (`RoleId`);");
        migrationBuilder.Sql("CREATE UNIQUE INDEX `IX_Subjects_Name` ON `Subjects` (`Name`);");
        migrationBuilder.Sql("CREATE INDEX `IX_TutorSubjects_SubjectId` ON `TutorSubjects` (`SubjectId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_Services_SubjectId` ON `Services` (`SubjectId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_Services_TutorId` ON `Services` (`TutorId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_TutorAvailabilities_ServiceId_StartAt` ON `TutorAvailabilities` (`ServiceId`, `StartAt`);");
        migrationBuilder.Sql("CREATE INDEX `IX_TutorAvailabilities_TutorId` ON `TutorAvailabilities` (`TutorId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_Reservations_AvailabilityId` ON `Reservations` (`AvailabilityId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_Reservations_ServiceId` ON `Reservations` (`ServiceId`);");
        migrationBuilder.Sql("CREATE INDEX `IX_Reservations_UserId_CreatedAt` ON `Reservations` (`UserId`, `CreatedAt`);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS `Reservations`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `TutorAvailabilities`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `Services`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `TutorSubjects`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `Subjects`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `Tutors`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetUserTokens`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetUserRoles`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetUserLogins`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetUserClaims`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetRoleClaims`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetUsers`;");
        migrationBuilder.Sql("DROP TABLE IF EXISTS `AspNetRoles`;");
    }
}
