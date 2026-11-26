[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repository 'OD.AI.slnx'
$catalogue = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'README.md')
$legacy = 'OllamaCli', 'GraniteTranslate'
$entries = ([xml](Get-Content -Raw -LiteralPath $solution)).SelectNodes('/Solution/Folder[@Name="/Samples/"]/Project')
$solutionPaths = @($entries | ForEach-Object { $_.GetAttribute('Path') })
$projects = @(Get-ChildItem -LiteralPath $PSScriptRoot -Directory | ForEach-Object {
    $project = Join-Path $_.FullName ($_.Name + '.csproj')
    if (Test-Path -LiteralPath $project) { $_.Name }
})

if ($projects.Count -eq 0 -or $projects.Count -ne $entries.Count) {
    throw 'The Samples solution folder does not match the project directories.'
}

foreach ($project in $projects) {
    $path = "samples/$project/$project.csproj"
    $program = Join-Path $PSScriptRoot "$project/Program.cs"
    if ($path -notin $solutionPaths -or
        !(Test-Path -LiteralPath $program) -or !$catalogue.Contains("$project/Program.cs")) {
        throw "Missing solution entry, runnable source, or index link for $project."
    }

    if ($project -notin $legacy) {
        $guide = Join-Path $PSScriptRoot "$project/README.md"
        if (!$catalogue.Contains("$project/README.md") -or !(Test-Path -LiteralPath $guide)) {
            throw "Missing guide for $project."
        }
        if (!(Select-String -LiteralPath $guide -SimpleMatch "dotnet run --project samples/$project")) {
            throw "Missing run command for $project."
        }
    }
}
Write-Output "Catalogue: $($projects.Count) projects, source links and run guides checked."

if (!$NoBuild) {
    dotnet build $solution -m:1 -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { throw 'The sample solution failed to build.' }
}

function Test-Sample([string] $Name, [string] $Expected, [string[]] $SampleArgs = @(), [int] $ExitCode = 0) {
    $binary = Join-Path $PSScriptRoot "$Name/bin/$Configuration/net10.0/$Name.dll"
    $output = & dotnet $binary @SampleArgs 2>&1
    if ($LASTEXITCODE -ne $ExitCode -or !(($output -join "`n").Contains($Expected))) {
        throw "Sample $Name failed. Expected '$Expected'. Output: $output"
    }
    Write-Output "PASS $Name"
}

$temporaryDirectory = [System.IO.Directory]::CreateTempSubdirectory('odai-samples-')
try {
    $file = Join-Path $temporaryDirectory.FullName 'profiles.json'
    Test-Sample -Name 'Chat.Capabilities' -Expected 'Structured output:'
    Test-Sample -Name 'Chat.ValidateTarget' -Expected 'Target configuration accepted.' -SampleArgs @('http://127.0.0.1:1234/v1/', 'fixture')
    Test-Sample -Name 'Chat.Cancellation' -Expected 'Acquisition cancelled.'
    Test-Sample -Name 'Chat.Diagnostics' -Expected 'ValidateTarget: Completed'
    Test-Sample -Name 'Embeddings.Capability' -Expected 'Supported'
    Test-Sample -Name 'Profiles.Memory' -Expected 'Client acquired from memory alias.' -SampleArgs @('fixture')
    Test-Sample -Name 'Profiles.Save' -Expected 'sample: revision 1' -SampleArgs @($file, 'sample', 'fixture')
    Test-Sample -Name 'Profiles.Load' -Expected 'sample: fixture, revision 1' -SampleArgs @($file, 'sample')
    Test-Sample -Name 'Profiles.Update' -Expected 'Revision 2: fixture-updated' -SampleArgs @($file, 'sample', 'fixture-updated')
    Test-Sample -Name 'Profiles.Load' -Expected 'sample: fixture-updated, revision 2' -SampleArgs @($file, 'sample')
    Test-Sample -Name 'Profiles.OpenClient' -Expected 'Client acquired from persistent profile.' -SampleArgs @($file, 'sample')

    foreach ($name in 'Ollama.Pull', 'Ollama.Load', 'Ollama.Unload') {
        Test-Sample -Name $name -Expected '--apply' -SampleArgs @('http://127.0.0.1:1/', 'fixture:latest') -ExitCode 2
    }
    foreach ($name in 'LmStudio.Download', 'LmStudio.Load', 'LmStudio.Unload') {
        Test-Sample -Name $name -Expected '--apply' -SampleArgs @('http://127.0.0.1:1/api/v1/', 'fixture') -ExitCode 2
    }
} finally {
    $resolved = Get-Item -LiteralPath $temporaryDirectory.FullName
    if ($resolved.FullName -eq $temporaryDirectory.FullName -and
        $resolved.Name.StartsWith('odai-samples-', [StringComparison]::Ordinal) -and
        $resolved.Parent.FullName -eq $temporaryDirectory.Parent.FullName) {
        Remove-Item -LiteralPath $resolved.FullName -Recurse -Force
    }
}
