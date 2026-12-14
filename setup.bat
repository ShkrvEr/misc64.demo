<# :
@echo off
setlocal
chcp 65001 > nul
set "MISC64_SETUP_FILE=%~f0"
set "MISC64_START_ASM="
if /I "%~1"=="--interactive" set "MISC64_START_ASM=1"
pushd "%~dp0" || exit /b 1
powershell -NoProfile -ExecutionPolicy Bypass -Command "Invoke-Expression ([System.IO.File]::ReadAllText($env:MISC64_SETUP_FILE, [System.Text.Encoding]::UTF8))"
set "MISC64_SETUP_RESULT=%ERRORLEVEL%"
popd
exit /b %MISC64_SETUP_RESULT%
#>

# Собираем один раз для всех окон
dotnet build .\misc64.csproj
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$mainCommand = "dotnet run --no-build -- --shell"
if ($env:MISC64_START_ASM -eq "1") {
    $mainCommand += " --interactive"
}

# позиционирование окон на экране
# Подключаем функцию Windows API для перемещения окон

$winApiCode = @"
[DllImport("user32.dll")]
public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);
"@
$win32 = Add-Type -MemberDefinition $winApiCode -Name "Win32" -Namespace "Native" -PassThru

# Получаем размеры рабочей области основного экрана (без панели задач)
Add-Type -AssemblyName System.Windows.Forms
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea

$screenX = $screen.X
$screenY = $screen.Y
$totalWidth  = $screen.Width
$totalHeight = $screen.Height

# Считаем размеры сетки: слева главное окно (45%), справа 4 окна (2x2)
$mainWidth = [int]($totalWidth * 0.45)
$subWidth  = [int](($totalWidth - $mainWidth) / 2)
$subHeight = [int]($totalHeight / 2)

# Вспомогательная функция для запуска и размещения окна
function Start-Window {
    param (
        [string]$Title,
        [string]$Command,
        [int]$X,
        [int]$Y,
        [int]$Width,
        [int]$Height
    )

    $psArgs = "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = '$Title'; $Command"
    $process = Start-Process powershell -ArgumentList $psArgs -PassThru

    # Ждем, пока окно физически появится в системе
    while ($process.MainWindowHandle -eq 0) {
        Start-Sleep -Milliseconds 50
        $process.Refresh()
    }

    # Перемещаем и задаем размеры
    [void]$win32::MoveWindow($process.MainWindowHandle, $X, $Y, $Width, $Height, $true)
}


# запуск всех окон

Start-Window -Title "MAIN"      -Command $mainCommand                               -X $screenX -Y $screenY -Width $mainWidth -Height $totalHeight
Start-Window -Title "REGISTERS" -Command "dotnet run --no-build -- --watch registers" -X ($screenX + $mainWidth)             -Y $screenY -Width $subWidth -Height $subHeight
Start-Window -Title "CODE"      -Command "dotnet run --no-build -- --watch code"      -X ($screenX + $mainWidth + $subWidth) -Y $screenY -Width $subWidth -Height $subHeight
Start-Window -Title "DATA"      -Command "dotnet run --no-build -- --watch data"      -X ($screenX + $mainWidth)             -Y ($screenY + $subHeight) -Width $subWidth -Height $subHeight
Start-Window -Title "HISTORY"   -Command "dotnet run --no-build -- --watch history"   -X ($screenX + $mainWidth + $subWidth) -Y ($screenY + $subHeight) -Width $subWidth -Height $subHeight
