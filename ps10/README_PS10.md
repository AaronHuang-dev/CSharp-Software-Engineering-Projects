# CS 3500 PS10 — Score Server

This solution merges the supplied PS9 project and PS10 client replacement files and adds the score web server.

1. Extract the entire ZIP to a new folder. Open Snake.sln in Rider using .NET 10 SDK.
2. In MySQL Workbench, select your course database and run SHOW TABLES;. If Games or Players already exists, inspect SHOW CREATE TABLE before running the schema. Do not drop existing tables. Run Database/schema.sql after verifying there are no conflicts. Verify both tables and keys.
3. Edit SnakeCore/Database/DatabaseSettings.cs. Replace [HOST], [DATABASE], [USER], and [PASSWORD] with your course credentials. Both applications use this single constant.
4. Restore NuGet packages (MySql.Data 9.4.0 is referenced in SnakeCore and WebServer), build the solution, and run all SnakeCoreTests, including WebServerTests.
5. Run GUI using its existing launch profile and connect to the course Snake server. Verify live rows in Games and Players, score preservation, disconnect times, and reconnection in Workbench.
6. While GUI runs, start WebServer separately (right-click project > Run, or use `dotnet run --project WebServer`). Browse http://localhost:8080/ and follow View Games and a game ID. Refresh to see current database records. An optional command-line port overrides 8080.
7. Test with an apostrophe in a player name, a score reset, remote and manual disconnect, page disposal, and an unavailable database. Restore valid credentials after testing.

The WebServer is a basic course HTTP server, not a production web service. It uses the existing NetworkConnection with a loopback-only TCP listener, one Task per client and a 5-second socket read timeout. No authentication is specified by the assignment. Browser-close notification is best effort; crashes can leave incomplete records. The in-memory write queue is not durable across process termination.

No build, test, NuGet restore or live database execution has been verified in the preparation environment (no .NET SDK). Package version 9.4.0 and port 8080 are implementation choices; verify against course requirements. Do not submit before local build and integration verification.
