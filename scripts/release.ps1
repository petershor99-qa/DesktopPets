param([Parameter(Mandatory)][ValidateSet('Download','Verify','Publish')][string]$Stage)
$ErrorActionPreference = 'Stop'
if ($env:VERSION -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') { throw 'Expected X.Y.Z' }
$tag = "v$env:VERSION"
function Invoke-GitHubCli {
    & gh @args
    if ($LASTEXITCODE) { throw 'GitHub request failed. Check releases and drafts before retrying.' }
}
if ($Stage -eq 'Download') {
    $runs = Invoke-GitHubCli api "repos/$env:GH_REPO/actions/workflows/ci.yml/runs?branch=main&head_sha=$env:GITHUB_SHA&status=success&per_page=50" | ConvertFrom-Json
    $run = $runs.workflow_runs | Where-Object { $_.event -in 'push','workflow_dispatch','schedule' -and $_.head_repository.full_name -eq $env:GH_REPO } | Select-Object -First 1
    if (!$run) { throw 'Run Windows CI on main first' }
    Invoke-GitHubCli run download $run.id -n DesktopPets-Windows -D dist
    "Source CI: $($run.html_url)" >> $env:GITHUB_STEP_SUMMARY
    return
}
$exe = Get-Item dist/DesktopPets.exe
if ($exe.VersionInfo.ProductVersion -cne $env:VERSION) { throw 'Version mismatch. Update the version by PR first.' }
$hash = (Get-FileHash $exe.FullName).Hash
if ((Get-Content dist/SHA256SUMS.txt -Raw).Trim() -ne "$hash  DesktopPets.exe") { throw 'Checksum mismatch' }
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
Invoke-GitHubCli release create $tag dist/DesktopPets.exe dist/SHA256SUMS.txt --draft --target $env:GITHUB_SHA --title "DesktopPets $env:VERSION" --generate-notes --notes "Закройте обеих кошек, замените DesktopPets.exe и запустите его. Настройки сохранятся."
$release = Invoke-GitHubCli release view $tag --json assets,targetCommitish,isDraft | ConvertFrom-Json
if (!$release.isDraft -or $release.targetCommitish -ne $env:GITHUB_SHA -or $release.assets.Count -ne 2) { throw 'Check draft' }
foreach ($n in 'DesktopPets.exe','SHA256SUMS.txt') {
    $asset = $release.assets | Where-Object name -eq $n
    if ($asset.digest -ne "sha256:$((Get-FileHash "dist/$n").Hash)") { throw 'Check draft files' }
}
Invoke-GitHubCli release edit $tag --draft=false --latest
foreach ($n in 'DesktopPets.exe','SHA256SUMS.txt') {
    Invoke-WebRequest "https://github.com/$env:GH_REPO/releases/download/$tag/$n" -OutFile "$env:RUNNER_TEMP/$n" -MaximumRetryCount 3 -RetryIntervalSec 4
    if ((Get-FileHash "$env:RUNNER_TEMP/$n").Hash -ne (Get-FileHash "dist/$n").Hash) { throw 'Public download mismatch' }
}
if ((Invoke-GitHubCli api "repos/$env:GH_REPO/releases/latest" --jq .tag_name) -ne $tag) { throw 'Check latest release' }
