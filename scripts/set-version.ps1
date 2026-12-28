param([Parameter(Mandatory)][ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')][string]$Version)
$ErrorActionPreference='Stop'
$v=[version]$Version
if ([Math]::Max($v.Major,[Math]::Max($v.Minor,$v.Build)) -gt 65534) { throw 'Version component exceeds 65534' }
$path=Join-Path $PSScriptRoot '../src/DesktopPets.cs'
$source=[IO.File]::ReadAllText($path)
if ($source -notmatch 'AssemblyInformationalVersion\("([0-9.]+)"\)') { throw 'Missing version' }
$old=$Matches[1]
if ($v -le [version]$old) { throw 'Version must increase' }
if (!$source.Contains("AssemblyVersion(`"$old.0`")")) {throw 'Inconsistent assembly version'}
$source=$source.Replace("AssemblyVersion(`"$old.0`")","AssemblyVersion(`"$Version.0`")").Replace("AssemblyInformationalVersion(`"$old`")","AssemblyInformationalVersion(`"$Version`")")
[IO.File]::WriteAllText($path,$source,[Text.UTF8Encoding]::new($true))
Write-Output "$old -> $Version"
