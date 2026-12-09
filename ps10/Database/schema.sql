-- CS 3500 PS10 - Score Server. Select the assigned database before running.
CREATE TABLE IF NOT EXISTS `Games` (
    `ID` INT UNSIGNED NOT NULL AUTO_INCREMENT COMMENT 'Unique game session ID.',
    `StartTime` DATETIME NOT NULL COMMENT 'Time when the client finished connecting.',
    `EndTime` DATETIME NULL DEFAULT NULL COMMENT 'Time when the client disconnected; NULL while active.',
    PRIMARY KEY (`ID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Players` (
    `ID` INT NOT NULL COMMENT 'Snake ID received from the server.',
    `GameID` INT UNSIGNED NOT NULL COMMENT 'Associated game session ID.',
    `Name` VARCHAR(255) NOT NULL COMMENT 'Snake name received from the server.',
    `MaxScore` INT NOT NULL COMMENT 'Highest score observed during this game.',
    `EnterTime` DATETIME NOT NULL COMMENT 'Time when the client first observed this player.',
    `LeaveTime` DATETIME NULL DEFAULT NULL COMMENT 'Time when the player left or the game ended; NULL while active.',
    PRIMARY KEY (`GameID`, `ID`),
    CONSTRAINT `FK_Players_Games` FOREIGN KEY (`GameID`) REFERENCES `Games` (`ID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
