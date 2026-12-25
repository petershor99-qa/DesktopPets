param([switch]$SkipSmokeTest)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The Windows .NET Framework 4.x C# compiler was not found.'
}

$build = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $build | Out-Null
$exe = Join-Path $build 'DesktopPets.exe'
$assetNames = 'shishonka.png','mouse.png','shishonka-extra.png','mouse-extra.png','mouse-wave-fixed.png','life.png','m-habits.png','s-habits.png','home.png','purr.wav'
$resources = foreach ($name in $assetNames) {
    $path = Join-Path $PSScriptRoot "assets\$name"
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing sprite sheet: $name" }
    "/resource:$path,$name"
}
$references = @(
    "/reference:$framework\WPF\WindowsBase.dll"
    "/reference:$framework\WPF\PresentationCore.dll"
    "/reference:$framework\WPF\PresentationFramework.dll"
    "/reference:$framework\System.Xaml.dll"
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
)
$sources = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
& $compiler /nologo /codepage:65001 /langversion:5 /target:winexe "/win32icon:$PSScriptRoot\assets\DesktopPets.ico" "/out:$exe" @references @resources @sources
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }

if (!$SkipSmokeTest) {
    $test = Start-Process -FilePath $exe -ArgumentList '--smoke-test' -WindowStyle Hidden -PassThru
    if (!$test.WaitForExit(30000)) {
        $test.Kill()
        throw 'Smoke test timed out.'
    }
    if ($test.ExitCode -ne 0) { throw "Smoke test failed with exit code $($test.ExitCode)." }
    Write-Output 'Smoke test passed.'
}
Write-Output $exe
