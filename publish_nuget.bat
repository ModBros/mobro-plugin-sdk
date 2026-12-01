@echo off
setlocal

REM usage: publish_nuget.bat <api-key> <feed-url>
REM   internal BaGet: https://baget.modbros.net/v3/index.json
REM   nuget.org:      https://api.nuget.org/v3/index.json
if "%~2"=="" (
    echo ERROR: missing api key or feed url. Usage: publish_nuget.bat ^<api-key^> ^<feed-url^>
    exit /b 1
)

set "FEED=%~2"

REM read the version to release from both projects, they are expected to be identical
set "CORE_VERSION="
set "SDK_VERSION="
for /f "tokens=3 delims=<>" %%v in ('findstr /r /c:"<VersionPrefix>" ".\SDK.Core\SDK.Core.csproj"') do set "CORE_VERSION=%%v"
for /f "tokens=3 delims=<>" %%v in ('findstr /r /c:"<VersionPrefix>" ".\SDK\SDK.csproj"') do set "SDK_VERSION=%%v"

if not defined CORE_VERSION (
    echo ERROR: no VersionPrefix found in SDK.Core\SDK.Core.csproj
    exit /b 1
)
if not defined SDK_VERSION (
    echo ERROR: no VersionPrefix found in SDK\SDK.csproj
    exit /b 1
)
if not "%CORE_VERSION%"=="%SDK_VERSION%" (
    echo ERROR: version mismatch. SDK.Core is %CORE_VERSION%, SDK is %SDK_VERSION%
    exit /b 1
)

set "CORE_PACKAGE=.\SDK.Core\bin\Release\MoBro.Plugin.SDK.Core.%SDK_VERSION%.nupkg"
set "SDK_PACKAGE=.\SDK\bin\Release\MoBro.Plugin.SDK.%SDK_VERSION%.nupkg"

echo Releasing version %SDK_VERSION% to %FEED%

REM clean the build dirs first, including the packages of previous releases
dotnet clean --configuration Release .\SDK.Core\
if errorlevel 1 exit /b 1
dotnet clean --configuration Release .\SDK\
if errorlevel 1 exit /b 1
del /q ".\SDK.Core\bin\Release\*.nupkg" 2>nul
del /q ".\SDK\bin\Release\*.nupkg" 2>nul

REM build the SDK projects
dotnet build --framework net10.0 --runtime win-x64 --no-self-contained --configuration Release .\SDK.Core\
if errorlevel 1 exit /b 1
dotnet build --framework net10.0 --runtime win-x64 --no-self-contained --configuration Release .\SDK\
if errorlevel 1 exit /b 1

if not exist "%CORE_PACKAGE%" (
    echo ERROR: %CORE_PACKAGE% was not built
    exit /b 1
)
if not exist "%SDK_PACKAGE%" (
    echo ERROR: %SDK_PACKAGE% was not built
    exit /b 1
)

REM publish to the feed, one explicit package per project
dotnet nuget push -s "%FEED%" -k %~1 "%CORE_PACKAGE%" --skip-duplicate
if errorlevel 1 exit /b 1
dotnet nuget push -s "%FEED%" -k %~1 "%SDK_PACKAGE%" --skip-duplicate
if errorlevel 1 exit /b 1

echo Published version %SDK_VERSION% to %FEED%
