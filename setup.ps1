<#
.SYNOPSIS
  One-time setup for the ShopLite training repo.
  1. Checks required tools and installs only the missing ones (winget).
  2. Initialises git, makes the first commit, creates the GitHub repo and pushes.
  3. Protects main (PR required) and adds the mentor / peer as collaborators.

.EXAMPLE
  .\setup.ps1
  .\setup.ps1 -Collaborators mentor-gh-user,vasantha-gh-user
  .\setup.ps1 -ToolsOnly
#>
param(
    [string[]]$Collaborators = @(),
    [ValidateSet('private', 'public')]
    [string]$Visibility = 'private',
    [string]$RepoName = 'dotnet-poc-t1-catalog-orders',
    [switch]$ToolsOnly
)

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    [ok]      $msg" -ForegroundColor Green }
function Write-Miss($msg) { Write-Host "    [missing] $msg" -ForegroundColor Yellow }

function Test-Command($name) { [bool](Get-Command $name -ErrorAction SilentlyContinue) }

function Update-SessionPath {
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                [Environment]::GetEnvironmentVariable('Path', 'User')
}

function Install-WingetPackage($id, $label) {
    if (-not (Test-Command 'winget')) {
        throw "winget is not available. Install '$label' manually, then re-run this script."
    }
    Write-Host "    installing $label ($id)..." -ForegroundColor Yellow
    winget install --id $id --exact --silent --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne -1978335189) {   # -1978335189 = already installed
        throw "winget failed to install $label (exit $LASTEXITCODE)."
    }
    Update-SessionPath
}

# ---------------------------------------------------------------- tools
Write-Step 'Checking tools'
$restartNeeded = $false

# Git
if (Test-Command 'git') { Write-Ok "git $((git --version) -replace 'git version ','')" }
else { Write-Miss 'git'; Install-WingetPackage 'Git.Git' 'Git' }

# GitHub CLI
if (Test-Command 'gh') { Write-Ok "gh $(((gh --version) | Select-Object -First 1) -replace 'gh version ','')" }
else { Write-Miss 'GitHub CLI'; Install-WingetPackage 'GitHub.cli' 'GitHub CLI' }

# .NET SDK (8 or later)
$sdkOk = $false
if (Test-Command 'dotnet') {
    $sdks = @(dotnet --list-sdks) | ForEach-Object { [int](($_ -split '\.')[0]) }
    $sdkOk = ($sdks | Where-Object { $_ -ge 8 }).Count -gt 0
}
if ($sdkOk) { Write-Ok ".NET SDK $((dotnet --version))" }
else { Write-Miss '.NET SDK 8+'; Install-WingetPackage 'Microsoft.DotNet.SDK.8' '.NET 8 SDK' }

# .NET 8 runtimes (the project targets net8.0; a newer SDK alone can build but not run/test it)
$runtimes = @(dotnet --list-runtimes)
if ($runtimes -match '^Microsoft\.NETCore\.App 8\.') { Write-Ok '.NET 8 runtime' }
else { Write-Miss '.NET 8 runtime'; Install-WingetPackage 'Microsoft.DotNet.Runtime.8' '.NET 8 Runtime' }
if ($runtimes -match '^Microsoft\.AspNetCore\.App 8\.') { Write-Ok 'ASP.NET Core 8 runtime' }
else { Write-Miss 'ASP.NET Core 8 runtime'; Install-WingetPackage 'Microsoft.DotNet.AspNetCore.8' 'ASP.NET Core 8 Runtime' }

# dotnet-ef global tool
if ((dotnet tool list -g) -match 'dotnet-ef') { Write-Ok 'dotnet-ef' }
else { Write-Miss 'dotnet-ef'; dotnet tool install --global dotnet-ef --version 8.* }

# Node.js LTS (20+)
$nodeOk = $false
if (Test-Command 'node') { $nodeOk = [int]((node --version).TrimStart('v').Split('.')[0]) -ge 20 }
if ($nodeOk) { Write-Ok "node $(node --version)" }
else { Write-Miss 'Node.js 20+ LTS'; Install-WingetPackage 'OpenJS.NodeJS.LTS' 'Node.js LTS' }

# Docker Desktop
if (Test-Command 'docker') {
    Write-Ok "docker $(((docker --version) -split ' ')[2].TrimEnd(','))"
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { Write-Host '    [note]    Docker is installed but not running. Start Docker Desktop before Week 1 Tuesday.' -ForegroundColor Yellow }
}
else {
    Write-Miss 'Docker Desktop'
    Install-WingetPackage 'Docker.DockerDesktop' 'Docker Desktop'
    $restartNeeded = $true
}

if ($restartNeeded) {
    Write-Host "`nDocker Desktop was installed. Sign out / restart Windows, start Docker Desktop once, then re-run this script." -ForegroundColor Yellow
}

if ($ToolsOnly) { Write-Host "`nTools check finished." -ForegroundColor Green; return }

# ---------------------------------------------------------------- git
Write-Step 'Initialising git'
if (-not (Test-Path '.git')) {
    git init -b main | Out-Null
    git add -A
    git commit -m 'chore: initial repo setup (README, PR template, editorconfig, gitignore, CLAUDE.md)' | Out-Null
    Write-Ok 'first commit on main'
} else { Write-Ok '.git already exists, skipping init' }

# ---------------------------------------------------------------- GitHub
Write-Step 'Creating GitHub repo'
gh auth status *> $null
if ($LASTEXITCODE -ne 0) { gh auth login --hostname github.com --git-protocol https --web }
$owner = gh api user --jq .login
$full  = "$owner/$RepoName"

gh repo view $full *> $null
if ($LASTEXITCODE -eq 0) {
    Write-Ok "$full already exists"
    if (-not ((git remote) -contains 'origin')) { git remote add origin "https://github.com/$full.git" }
    git push -u origin main
} else {
    gh repo create $full "--$Visibility" --source . --remote origin --push `
        --description 'ShopLite: Product Catalog & Orders: .NET 8 + React micro-frontends/microservices training POC'
    Write-Ok "created https://github.com/$full ($Visibility)"
}

# ---------------------------------------------------------------- protect main
Write-Step 'Protecting main'
$protection = @{
    required_status_checks        = $null
    enforce_admins                = $true
    required_pull_request_reviews = @{ required_approving_review_count = 0; dismiss_stale_reviews = $true }
    restrictions                  = $null
    allow_force_pushes            = $false
    allow_deletions               = $false
} | ConvertTo-Json -Depth 5
$tmp = New-TemporaryFile
Set-Content -Path $tmp -Value $protection -Encoding ascii
gh api -X PUT "repos/$full/branches/main/protection" --input $tmp *> $null
if ($LASTEXITCODE -eq 0) { Write-Ok 'main requires a pull request; force-push and delete blocked' }
else {
    Write-Host '    [note]    GitHub refused branch protection. On a free account this only works for PUBLIC repos.' -ForegroundColor Yellow
    Write-Host '              Either re-run with -Visibility public, upgrade to GitHub Pro, or ask your mentor about a company org.' -ForegroundColor Yellow
}
Remove-Item $tmp

# ---------------------------------------------------------------- collaborators
foreach ($user in $Collaborators) {
    gh api -X PUT "repos/$full/collaborators/$user" -f permission=push *> $null
    if ($LASTEXITCODE -eq 0) { Write-Ok "invited $user" } else { Write-Host "    [note]    could not invite $user" -ForegroundColor Yellow }
}
if ($Collaborators.Count -eq 0) {
    Write-Host "    [todo]    add mentor + Vasantha: .\setup.ps1 -Collaborators <mentor>,<vasantha>  (safe to re-run)" -ForegroundColor Yellow
}

# ---------------------------------------------------------------- first feature branch
Write-Step 'Creating Week 1 branch'
$branch = 'feature/week1-catalog-api'
if (-not (git branch --list $branch)) { git switch -c $branch | Out-Null } else { git switch $branch | Out-Null }
Write-Ok "on $branch. Start building here, then open the Week 1 PR to main"

Write-Host "`nDone: https://github.com/$full" -ForegroundColor Green
