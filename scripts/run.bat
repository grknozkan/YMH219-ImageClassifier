@echo off
chcp 65001 >nul
echo ========================================================
echo   YMH219 - ML.NET Image Classifier Baslatiliyor...
echo ========================================================
cd /d "%~dp0\.."
dotnet run --project src\ImageClassifierApp\ImageClassifierApp.csproj
