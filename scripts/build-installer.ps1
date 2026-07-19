param(
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')]
    [string]$Version = '0.1.0',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipTests,
    [switch]$PublishOnly
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$solutionPath = Join-Path $repositoryRoot 'Scena.slnx'
$projectPath = Join-Path $repositoryRoot 'src\Scena.Desktop\Scena.Desktop.csproj'
$publishPath = Join-Path $repositoryRoot 'artifacts\publish\Scena-win-x64'
$installerPath = Join-Path $repositoryRoot 'artifacts\installer'
$agentProfile = if ($Configuration -eq 'Release') { 'release' } else { 'debug' }
$agentPath = Join-Path $repositoryRoot "src\Scena.Agent\target\$agentProfile\scena-agent.exe"
$iconScript = Join-Path $repositoryRoot 'scripts\New-ScenaIcon.ps1'
$installerScript = Join-Path $repositoryRoot 'installer\Scena.iss'

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory)]
        [string]$Executable,
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "La commande '$Executable' a échoué avec le code $LASTEXITCODE."
    }
}

function Find-InnoCompiler {
    $candidates = @()
    if ($env:ISCC_PATH) {
        $candidates += $env:ISCC_PATH
    }

    if ($env:ProgramFiles) {
        $candidates += (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
        $candidates += (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    }

    if (${env:ProgramFiles(x86)}) {
        $candidates += (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe')
        $candidates += (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
    }

    return $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}

Push-Location $repositoryRoot
try {
    & $iconScript

    if (Test-Path -LiteralPath $publishPath) {
        Remove-Item -LiteralPath $publishPath -Recurse -Force
    }

    New-Item -ItemType Directory -Path $publishPath -Force | Out-Null
    New-Item -ItemType Directory -Path $installerPath -Force | Out-Null

    Invoke-CheckedCommand 'dotnet' @(
        'restore', $solutionPath,
        '--configfile', (Join-Path $repositoryRoot 'NuGet.Config'),
        '--runtime', 'win-x64'
    )

    if (-not $SkipTests) {
        Invoke-CheckedCommand 'dotnet' @(
            'test', $solutionPath,
            '--configuration', $Configuration,
            '--no-restore'
        )
    }

    Invoke-CheckedCommand 'dotnet' @(
        'publish', $projectPath,
        '--configuration', $Configuration,
        '--runtime', 'win-x64',
        '--self-contained', 'true',
        '--no-restore',
        '--output', $publishPath,
        '-p:Platform=x64',
        "-p:Version=$Version",
        '-p:DebugType=None',
        '-p:DebugSymbols=false'
    )

    if (-not (Test-Path -LiteralPath $agentPath)) {
        throw "L'agent Rust publié est introuvable : $agentPath"
    }

    Copy-Item -LiteralPath $agentPath -Destination (Join-Path $publishPath 'scena-agent.exe') -Force

    $requiredFiles = @(
        'Scena.exe',
        'Scena.pri',
        'scena-agent.exe',
        'Localization\Resources\English.xaml',
        'Localization\Resources\French.xaml',
        'Localization\Resources\SimplifiedChinese.xaml'
    )

    foreach ($requiredFile in $requiredFiles) {
        if (-not (Test-Path -LiteralPath (Join-Path $publishPath $requiredFile))) {
            throw "Le fichier requis '$requiredFile' manque dans la publication."
        }
    }

    if ($PublishOnly) {
        Write-Host "Publication prête : $publishPath"
        return
    }

    $compiler = Find-InnoCompiler
    if (-not $compiler) {
        throw "ISCC.exe est introuvable. Installez Inno Setup 6.3 ou 7, ou définissez ISCC_PATH, puis relancez ce script."
    }

    Invoke-CheckedCommand $compiler @(
        "/DAppVersion=$Version",
        $installerScript
    )

    $setupPath = Join-Path $installerPath "Scena-Setup-$Version-win-x64.exe"
    if (-not (Test-Path -LiteralPath $setupPath)) {
        throw "L'installeur attendu est introuvable : $setupPath"
    }

    Write-Host "Installeur prêt : $setupPath"
}
finally {
    Pop-Location
}
