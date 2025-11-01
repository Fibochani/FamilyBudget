@echo off
setlocal ENABLEDELAYEDEXPANSION
title FamilyBudget Starter
echo ============================================
echo    Starting FamilyBudget (FamilyBudget)
echo ============================================

set "ROOT=D:\Project"
set "WEB=%ROOT%\src\FamilyBudget.Web\FamilyBudget.Web"
set "PHP_DOCROOT=%WEB%\wwwroot\php"

echo [INFO] Web folder:  %WEB%
echo [INFO] PHP folder:  %PHP_DOCROOT%
echo.

echo [INFO] Стартиране на SQL Server...
net start MSSQL$SQLEXPRESS >nul 2>&1
if errorlevel 1 (
  echo [WARN] SQL Server вече е стартиран или не е намерен.
)
echo.

cd /d "%WEB%"
set ASPNETCORE_URLS=http://localhost:5125
echo [INFO] Стартиране на .NET API на %ASPNETCORE_URLS% ...
start "API Server" cmd /k "dotnet run"
echo.

echo [INFO] Стартиране на PHP на http://localhost:8081 ...
cd /d "%PHP_DOCROOT%"
start "PHP Server" cmd /k "php -S localhost:8081"
echo.

timeout /t 5 >nul
start "" "http://localhost:5125/Auth/Login"
echo [INFO] Всички процеси са стартирани успешно.
echo.
pause
endlocal
