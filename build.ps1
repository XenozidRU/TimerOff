# Сборка timeroff2.exe одним файлом.
# Используется встроенный компилятор .NET Framework (есть в любой Windows 10/11),
# поэтому итоговый exe не требует установки рантайма и переносим.
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

$fw64 = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc  = "$fw64\csc.exe"
if (-not (Test-Path $csc)) {
    $fw64 = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"
    $csc  = "$fw64\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe (.NET Framework 4) не найден" }

$refs = @('System.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll') |
    ForEach-Object { "/reference:$fw64\$_" }

& $csc /nologo /target:winexe /optimize+ `
    "/win32manifest:$dir\app.manifest" `
    "/win32icon:$dir\timeroff2.ico" `
    $refs `
    "/out:$dir\timeroff2.exe" `
    "$dir\Program.cs"

if ($LASTEXITCODE -ne 0) { throw "компиляция завершилась с кодом $LASTEXITCODE" }
$exe = Get-Item "$dir\timeroff2.exe"
"OK: $($exe.FullName)  ($([math]::Round($exe.Length / 1KB)) КБ)"