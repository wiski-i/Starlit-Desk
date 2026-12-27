param(
    [ValidatePattern('^[A-Za-z0-9_.-]+\.exe$')]
    [string]$OutputName = 'StarlitDesk.exe',
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The Windows .NET Framework 4.x C# compiler was not found.'
}

$output = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$references = @(
    'WPF\WindowsBase.dll'
    'WPF\UIAutomationClient.dll'
    'WPF\UIAutomationTypes.dll'
    'System.Drawing.dll'
    'System.Windows.Forms.dll'
)
$arguments = @(
    '/nologo'
    '/target:winexe'
    '/optimize+'
    '/warnaserror+'
    '/codepage:65001'
    "/win32icon:$PSScriptRoot\branding\StarlitDesk.ico"
    "/resource:$PSScriptRoot\branding\StarlitDesk.png,StarlitDesk.Logo"
    "/win32manifest:$PSScriptRoot\app.manifest"
    "/out:$output\$OutputName"
)
$arguments += $references | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$arguments += Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' |
    ForEach-Object FullName
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Build failed (compiler exit code $LASTEXITCODE)." }

if ($Check) {
    $testExe = Join-Path $output ('Checks-' + $OutputName)
    $testArgs = $arguments | Where-Object { $_ -notlike '/target:*' -and $_ -notlike '/out:*' }
    & $compiler /target:exe /main:SnowDesk.RenderChecks "/out:$testExe" @testArgs "$PSScriptRoot\tests\RenderChecks.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile render checks.' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw 'Render checks failed.' }
}
