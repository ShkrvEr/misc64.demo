<# :
@echo off
chcp 65001 > nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "Invoke-Expression ([System.IO.File]::ReadAllText('%~f0', [System.Text.Encoding]::UTF8))"
exit /b
#>

# выбор файла для запуска
$testsDir = "C:\Desktop\misc64.demo\tests"
$files = Get-ChildItem -Path $testsDir -File

if ($files.Count -eq 0) {
    Write-Host "В папке $testsDir не найдено ни одного файла!" -ForegroundColor Red
    Pause
    exit
}

Write-Host "Доступные файлы в $testsDir`n" -ForegroundColor Cyan
for ($i = 0; $i -lt $files.Count; $i++) {
    Write-Host "[$($i + 1)] $($files[$i].Name)"
}

Write-Host ""
$choice = Read-Host "Введите номер файла (1-$($files.Count))"
$index = ($choice -as [int]) - 1

if ($null -eq $index -or $index -lt 0 -or $index -ge $files.Count) {
    Write-Host "Неверный выбор!" -ForegroundColor Red
    Pause
    exit
}

$selectedFile = $files[$index].FullName
Write-Host "`nЗапуск файла: $selectedFile`n" -ForegroundColor Green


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

Start-Window -Title "MAIN"  -Command "dotnet run -- --run '$selectedFile'" -X $screenX -Y $screenY -Width $mainWidth -Height $totalHeight
Start-Window -Title "REGISTERS" -Command "dotnet run -- --watch registers" -X ($screenX + $mainWidth)             -Y $screenY -Width $subWidth -Height $subHeight
Start-Window -Title "CODE"      -Command "dotnet run -- --watch code"      -X ($screenX + $mainWidth + $subWidth) -Y $screenY -Width $subWidth -Height $subHeight
Start-Window -Title "DATA"      -Command "dotnet run -- --watch data"      -X ($screenX + $mainWidth)             -Y ($screenY + $subHeight) -Width $subWidth -Height $subHeight
Start-Window -Title "HISTORY"   -Command "dotnet run -- --watch history"   -X ($screenX + $mainWidth + $subWidth) -Y ($screenY + $subHeight) -Width $subWidth -Height $subHeight
