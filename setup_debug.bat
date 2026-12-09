@echo off
start powershell -NoExit -Command "mode con: cols=100 lines=30; dotnet run -- --run C:\Desktop\misc64.demo\tests\unknown-command.asm"
start powershell -NoExit -Command "mode con: cols=50 lines=20; dotnet run -- --watch registers"
start powershell -NoExit -Command "mode con: cols=50 lines=20; dotnet run -- --watch code"
start powershell -NoExit -Command "mode con: cols=50 lines=20; dotnet run -- --watch data"
start powershell -NoExit -Command "mode con: cols=50 lines=20; dotnet run -- --watch history"