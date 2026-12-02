@echo off
title IS Rezervace mistnosti - Spoustec
echo Spoustim webovy portal (http://localhost:5001) a desktopoveho klienta recepce (WPF)...

start "IS Rezervace - Web (Razor Pages)" cmd /k "dotnet run --project RezervaceWeb\RezervaceWeb.csproj --urls http://localhost:5001"
timeout /t 3 /nobreak >nul
start "" http://localhost:5001/Login
start "" dotnet run --project RezervaceDesktop\RezervaceDesktop.csproj
