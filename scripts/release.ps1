param([Parameter(Mandatory)][ValidateSet('Download','Verify','Publish')][string]$Stage)
$ErrorActionPreference = 'Stop'
if ($env:VERSION -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') { throw 'Expected X.Y.Z' }
$tag = "v$env:VERSION"
$images = @("DesktopPets-$env:VERSION-osx-arm64.dmg","DesktopPets-$env:VERSION-osx-x64.dmg")
$names = @('DesktopPets.exe','SHA256SUMS.txt','SHA256SUMS-macOS.txt') + $images
function Invoke-GitHubCli {
    & gh @args
    if ($LASTEXITCODE) { throw 'GitHub request failed. Check releases and drafts before retrying.' }
}
function Find-Draft {
    $releases = Invoke-GitHubCli api "repos/$env:GH_REPO/releases?per_page=100" | ConvertFrom-Json
    $drafts = @($releases | Where-Object { $_.draft -and $_.tag_name -ceq $tag })
    if ($drafts.Count -gt 1) { throw 'Multiple drafts for this version' }
    if ($drafts.Count) { return $drafts[0] }
}
if ($Stage -eq 'Download') {
    $source = $env:GITHUB_SHA
    $draft = Find-Draft
    if ($draft) {
        $source = $draft.target_commitish
        if ($source -cnotmatch '^[a-f0-9]{40}$') { throw 'Expected an exact draft commit' }
        if ($source -ne $env:GITHUB_SHA) {
            $diff = Invoke-GitHubCli api "repos/$env:GH_REPO/compare/$source...$env:GITHUB_SHA" | ConvertFrom-Json
            if ($diff.status -ne 'ahead' -or $diff.files.Count -ge 300) { throw 'Draft ancestry or diff requires review' }
            foreach ($file in $diff.files) {
                if ($file.status -ne 'modified' -or $file.filename -cnotin 'scripts/release.ps1','.github/workflows/release.yml','docs/RELEASE.md','CHANGELOG.md') { throw 'Draft differs from main outside release tooling or documentation' }
            }
        }
    }
    "SOURCE_SHA=$source" >> $env:GITHUB_ENV
    "DRAFT_ID=$($draft.id)" >> $env:GITHUB_ENV
    $runs = Invoke-GitHubCli api "repos/$env:GH_REPO/actions/workflows/ci.yml/runs?branch=main&head_sha=$source&status=success&per_page=50" | ConvertFrom-Json
    $run = $runs.workflow_runs | Where-Object { $_.event -in 'push','workflow_dispatch','schedule' -and $_.head_repository.full_name -eq $env:GH_REPO } | Select-Object -First 1
    if (!$run) { throw 'Run Windows CI on main first' }
    Invoke-GitHubCli run download $run.id -n DesktopPets-Windows -D dist
    $macRuns = Invoke-GitHubCli api "repos/$env:GH_REPO/actions/workflows/macos.yml/runs?branch=main&head_sha=$source&status=success&per_page=50" | ConvertFrom-Json
    $mac = $macRuns.workflow_runs | Where-Object { $_.event -in 'push','workflow_dispatch' -and $_.head_repository.full_name -eq $env:GH_REPO -and $_.head_sha -eq $source } | Select-Object -First 1
    if (!$mac) { throw 'Run macOS on the same main commit first' }
    $lines = foreach ($rid in 'osx-arm64','osx-x64') {
        Invoke-GitHubCli run download $mac.id -n "DesktopPets-$rid" -D $rid | Out-Host
        $name = "DesktopPets-$env:VERSION-$rid.dmg"
        $sum = (Get-Content "$rid/SHA256SUMS.txt" -Raw).Trim()
        if ($sum -cne "$((Get-FileHash "$rid/$name").Hash.ToLowerInvariant())  $name") { throw "Checksum mismatch: $rid" }
        Copy-Item "$rid/$name" dist/
        $sum
    }
    Set-Content dist/SHA256SUMS-macOS.txt -Value $lines -Encoding ascii
    "macOS CI: $($mac.html_url)" >> $env:GITHUB_STEP_SUMMARY
    "Source CI: $($run.html_url)" >> $env:GITHUB_STEP_SUMMARY
    return
}
$exe = Get-Item dist/DesktopPets.exe
if ($exe.VersionInfo.ProductVersion -cne $env:VERSION) { throw 'Version mismatch. Update the version by PR first.' }
$hash = (Get-FileHash $exe.FullName).Hash
if ((Get-Content dist/SHA256SUMS.txt -Raw).Trim() -ne "$hash  DesktopPets.exe") { throw 'Checksum mismatch' }
$manifest = @(Get-Content dist/SHA256SUMS-macOS.txt)
if ($manifest.Count -ne 2) { throw 'Expected two Mac checksums' }
foreach ($name in $images) {
    $file = Get-Item "dist/$name"
    $sum = (Get-FileHash $file.FullName).Hash.ToLowerInvariant()
    if ($file.Length -lt 512 -or $manifest -cnotcontains "$sum  $name") { throw "Invalid image: $name" }
    "$name SHA256 $sum" >> $env:GITHUB_STEP_SUMMARY
}
if ($Stage -eq 'Verify') {
    & $exe.FullName --smoke-test | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Standalone test failed' }
    "DesktopPets $env:VERSION · SHA256 $hash" >> $env:GITHUB_STEP_SUMMARY
    return
}
if ($env:GITHUB_REF -ne 'refs/heads/main' -or $env:GITHUB_EVENT_NAME -ne 'workflow_dispatch' -or !$env:GITHUB_SHA) { throw 'Use Release DesktopPets on main' }
$main = Invoke-GitHubCli api "repos/$env:GH_REPO/commits/main" --jq .sha
if ($main -ne $env:GITHUB_SHA) { throw 'main changed' }
$latest = Invoke-GitHubCli api "repos/$env:GH_REPO/releases/latest" --jq .tag_name
if ([version]$env:VERSION -le [version]$latest.TrimStart('v')) { throw 'Version must increase' }
$refs = Invoke-GitHubCli api "repos/$env:GH_REPO/git/matching-refs/tags/$tag" --jq '.[].ref'
if ($refs -contains "refs/tags/$tag") { throw 'Tag exists' }
if (!$env:DRAFT_ID) {
    if ($env:SOURCE_SHA -ne $env:GITHUB_SHA -or (Find-Draft)) { throw 'Unexpected draft or revision' }
    $paths = $names | ForEach-Object { "dist/$_" }
    $base = "https://github.com/$env:GH_REPO/releases/download/$tag"
    $notes = @"
[Windows]($base/DesktopPets.exe) · [SHA-256]($base/SHA256SUMS.txt) · [Apple Silicon]($base/$($images[0])) · [Intel]($base/$($images[1])) · [SHA-256 для Mac]($base/SHA256SUMS-macOS.txt)

Windows — закройте обеих кошек, замените DesktopPets.exe и запустите его. Настройки сохранятся.

macOS 14+ — проверьте SHA-256, откройте DMG и перенесите DesktopPets в «Программы». У приложения нет Developer ID и нотариализации Apple. [Первый запуск без сертификата](https://github.com/$env:GH_REPO/blob/$tag/docs/MACOS.md).
"@
    Set-Content "$env:RUNNER_TEMP/notes.md" $notes -Encoding utf8
    Invoke-GitHubCli release create $tag @paths --draft --target $env:GITHUB_SHA --title "DesktopPets $env:VERSION · Windows и macOS" --generate-notes --notes-file "$env:RUNNER_TEMP/notes.md"
}
$release = Find-Draft
if (!$release -or $release.prerelease -or $release.target_commitish -ne $env:SOURCE_SHA -or $release.assets.Count -ne $names.Count -or ($env:DRAFT_ID -and $release.id -ne $env:DRAFT_ID)) { throw 'Check draft' }
foreach ($n in $names) {
    $asset = $release.assets | Where-Object name -eq $n
    if ($asset.digest -ne "sha256:$((Get-FileHash "dist/$n").Hash)") { throw 'Check draft files' }
}
Invoke-GitHubCli api --method PATCH "repos/$env:GH_REPO/releases/$($release.id)" -F 'draft=false' -f 'make_latest=true' --jq .html_url
foreach ($n in $names) {
    Invoke-WebRequest "https://github.com/$env:GH_REPO/releases/download/$tag/$n" -OutFile "$env:RUNNER_TEMP/$n" -MaximumRetryCount 3 -RetryIntervalSec 4
    if ((Get-FileHash "$env:RUNNER_TEMP/$n").Hash -ne (Get-FileHash "dist/$n").Hash) { throw 'Public download mismatch' }
}
if ((Invoke-GitHubCli api "repos/$env:GH_REPO/releases/latest" --jq .tag_name) -ne $tag) { throw 'Check latest release' }
