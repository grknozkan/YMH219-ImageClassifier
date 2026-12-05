@echo off
chcp 65001 >nul
echo ========================================================
echo   YMH219 - ML.NET Image Classifier Derleme Betigi
echo ========================================================
cd /d "%~dp0\.."
dotnet build YMH219-ImageClassifier.sln -c Release
if %ERRORLEVEL% NEQ 0 (
    echo [HATA] Derleme basarisiz oldu!
    pause
    exit /b %ERRORLEVEL%
)
echo [BASARILI] Proje hatasiz derlendi.
pause
