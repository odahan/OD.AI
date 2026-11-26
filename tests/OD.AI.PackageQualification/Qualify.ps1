[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Prepare', 'Installed', 'InstalledProof', 'Lifecycle', 'Core', 'Record')]
    [string] $Step,
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$OutputDirectory) {
    $OutputDirectory = Join-Path $repo 'artifacts/lot-009'
}
$output = (New-Item -ItemType Directory -Force -Path $OutputDirectory).FullName
$candidate = '0.4.0-preview.11'
$previous = '0.4.0-preview.10'
$feed = Join-Path $output 'feed'
$dependencies = Join-Path $output 'dependencies'
$configuration = Join-Path $output 'NuGet.Config'
$reports = Join-Path $output 'reports'
$env:DOTNET_CLI_HOME = Join-Path $repo 'artifacts/dotnet'
$env:DOTNET_NOLOGO = '1'

function Invoke-DotNet {
    param([string] $Log, [string[]] $Arguments)
    $path = Join-Path $reports $Log
    Push-Location $repo
    try {
        & dotnet @Arguments 2>&1 | Tee-Object -FilePath $path
        if ($LASTEXITCODE -ne 0) { throw "dotnet failed. See $path." }
    }
    finally { Pop-Location }
}

function Restore-Consumer {
    param([string] $Project, [string] $Cache, [string] $Log, [switch] $Locked)
    $restoreArgs = @('restore', $Project, '--configfile', $configuration, '--packages', $Cache,
        '--use-lock-file', '--no-http-cache', '-p:NuGetAudit=false', '-m:1')
    if ($Locked) { $restoreArgs += '--locked-mode' }
    Invoke-DotNet $Log $restoreArgs
}

function Assert-PackageFile {
    param([string] $File, [string] $Id, [string] $Version, [string] $Entry)
    $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $feed "$Id.$Version.nupkg"))
    try {
        $payload = @($archive.Entries | Where-Object FullName -Like $Entry)
        if ($payload.Count -ne 1) { throw "Expected one $Entry in $Id $Version." }
        $stream = $payload[0].Open()
        try { $expected = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
        $actual = (Get-FileHash -LiteralPath $File).Hash
        if ($actual -ne $expected) { throw "$File differs from the package payload." }
        "$Id $Version SHA-256 $actual matches $File"
    }
    finally { $archive.Dispose() }
}

function Assert-PackageGraph {
    param([string] $AssetsFile, [string] $Cache, [string] $Version, [switch] $Wpf)
    $assets = Get-Content -LiteralPath $AssetsFile -Raw | ConvertFrom-Json -AsHashtable
    $identities = @("OD.AI/$Version")
    if ($Wpf) { $identities += "OD.AI.Wpf/$Version" }
    $roots = @($assets.packageFolders.Keys)
    if ($roots.Count -ne 1 -or [IO.Path]::TrimEndingDirectorySeparator($roots[0]) -ne $Cache) {
        throw "Unexpected NuGet package folders for $AssetsFile."
    }
    foreach ($identity in $identities) {
        if ($assets.libraries[$identity].type -ne 'package') { throw "Missing installed $identity in $AssetsFile." }
    }
    if (!$Wpf -and @($assets.libraries.Keys -like 'OD.AI.Wpf/*').Count -ne 0) {
        throw 'The CLI graph unexpectedly contains OD.AI.Wpf.'
    }
    "$AssetsFile"
    $assets.libraries.Keys | Sort-Object
}

function Prepare {
    New-Item -ItemType Directory -Force -Path $feed, $dependencies, $reports | Out-Null
    foreach ($file in 'Directory.Build.props', 'Directory.Build.targets') {
        Copy-Item -LiteralPath (Join-Path $repo $file) -Destination $output -Force
    }
    foreach ($item in @(@('lot-020', $previous), @('lot-021', $candidate))) {
        $lot, $version = $item
        $lotPath = Join-Path $repo "artifacts/$lot"
        $manifest = Get-Content -LiteralPath (Join-Path $lotPath 'manifest-sha256.txt')
        foreach ($id in 'OD.AI', 'OD.AI.Wpf') {
            $relative = "feed/$id.$version.nupkg"
            $entry = @($manifest | Where-Object { $_.EndsWith("  $relative", [StringComparison]::Ordinal) })
            if ($entry.Count -ne 1) { throw "Missing provenance for $relative." }
            $source = Join-Path $lotPath $relative
            $hash = (Get-FileHash -LiteralPath $source).Hash
            if ($hash -ne ($entry[0] -split '  ', 2)[0]) { throw "Origin hash mismatch for $relative." }
            Copy-Item -LiteralPath $source -Destination $feed -Force
            "$hash  $lot/$relative"
        }
    }

    $assetPaths = @(
        'src/OD.AI/obj/project.assets.json',
        'src/OD.AI.Wpf/obj/project.assets.json',
        'tests/OD.AI.Tests/obj/project.assets.json',
        'tests/OD.AI.Wpf.Tests/obj/project.assets.json'
    )
    foreach ($path in $assetPaths) {
        $assets = Get-Content -LiteralPath (Join-Path $repo $path) -Raw | ConvertFrom-Json -AsHashtable
        foreach ($library in $assets.libraries.GetEnumerator()) {
            if ($library.Value.type -ne 'package') { continue }
            $id, $version = $library.Key.ToLowerInvariant() -split '/', 2
            if ($id -in 'od.ai', 'od.ai.wpf') { continue }
            $name = "$id.$version.nupkg"
            $target = Join-Path $dependencies $name
            if (Test-Path -LiteralPath $target) { continue }
            $sources = @($assets.packageFolders.Keys | ForEach-Object {
                Join-Path $_ "$id/$version/$name"
            } | Where-Object { Test-Path -LiteralPath $_ })
            if ($sources.Count -eq 0) { throw "Missing previously restored dependency $name." }
            Copy-Item -LiteralPath $sources[0] -Destination $target
        }
    }

    @'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="candidate" value="feed" />
    <add key="dependencies" value="dependencies" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="candidate">
      <package pattern="OD.AI" />
      <package pattern="OD.AI.Wpf" />
    </packageSource>
    <packageSource key="dependencies">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
'@ | Set-Content -LiteralPath $configuration -Encoding utf8
}

function Test-Installed {
    $consumer = Join-Path $output 'installed'
    $cache = Join-Path $output 'installed-cache'
    if (Test-Path -LiteralPath $cache) { throw 'Use a new output directory for an independent clean installation.' }
    $testRoot = Join-Path $consumer 'tests'
    New-Item -ItemType Directory -Force -Path $testRoot | Out-Null
    [xml]$coreProject = Get-Content -LiteralPath (Join-Path $repo 'src/OD.AI/OD.AI.csproj') -Raw
    $sourceRoot = $repo
    $sourceSolution = 'OD.AI.slnx'
    if ($candidate -notin @($coreProject.Project.PropertyGroup.Version)) {
        $sourceRoot = Join-Path $repo 'artifacts/lot-009/installed'
        $sourceSolution = 'Installed.slnx'
    }
    [xml]$solution = Get-Content -LiteralPath (Join-Path $sourceRoot $sourceSolution) -Raw
    foreach ($project in @($solution.Solution.Project)) {
        if (!$project.Path.StartsWith('tests/')) {
            $null = $solution.Solution.RemoveChild($project)
            continue
        }
        $original = Join-Path $sourceRoot $project.Path
        $projectDir = Split-Path -Parent $original
        $destination = Join-Path $testRoot (Split-Path -Leaf $projectDir)
        New-Item -ItemType Directory -Force -Path $destination | Out-Null
        Get-ChildItem -LiteralPath $projectDir -File -Filter '*.cs' | Copy-Item -Destination $destination
        foreach ($fixture in 'SpeechFixtures', 'ImageFixtures') {
            $source = Join-Path $projectDir $fixture
            if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $destination -Recurse }
        }

        $projectText = Get-Content -LiteralPath $original -Raw
        $projectText = [regex]::Replace($projectText, '<ProjectReference Include="../../src/(OD\.AI(?:\.Wpf)?)/[^"]+" />',
            '<PackageReference Include="$1" Version="[' + $candidate + ']" />')
        $projectText | Set-Content -LiteralPath (Join-Path $consumer $project.Path) -Encoding utf8
    }
    $solutionPath = Join-Path $consumer 'Installed.slnx'
    $solution.Save($solutionPath)

    Restore-Consumer $solutionPath $cache 'installed-restore.txt'
    Restore-Consumer $solutionPath $cache 'installed-locked-restore.txt' -Locked
    $cli = Join-Path $testRoot 'OD.AI.ClaudeProbe'
    $wpf = Join-Path $testRoot 'OD.AI.MafProbe'
    & {
        Assert-PackageGraph (Join-Path $cli 'obj/project.assets.json') $cache $candidate
        Assert-PackageGraph (Join-Path $wpf 'obj/project.assets.json') $cache $candidate -Wpf
    } | Set-Content -LiteralPath (Join-Path $reports 'installed-graphs.txt')
    Invoke-DotNet 'installed-build.txt' @('build', $solutionPath, '-c', 'Release', '--no-restore', '-m:1')
    Invoke-DotNet 'installed-tests.txt' @('test', $solutionPath, '-c', 'Release', '--no-build', '--no-restore', '-m:1')
    Complete-InstalledProof
}

function Complete-InstalledProof {
    $consumer = Join-Path $output 'installed'
    $testRoot = Join-Path $consumer 'tests'
    $cli = Join-Path $testRoot 'OD.AI.ClaudeProbe'
    $wpf = Join-Path $testRoot 'OD.AI.MafProbe'
    [xml]$solution = Get-Content -LiteralPath (Join-Path $consumer 'Installed.slnx') -Raw
    & {
        Assert-PackageFile (Join-Path $cli 'bin/Release/net10.0/OD.AI.dll') 'OD.AI' $candidate 'lib/net10.0/OD.AI.dll'
        Assert-PackageFile (Join-Path $wpf 'bin/Release/net10.0-windows/OD.AI.dll') 'OD.AI' $candidate 'lib/net10.0/OD.AI.dll'
        Assert-PackageFile (Join-Path $wpf 'bin/Release/net10.0-windows/OD.AI.Wpf.dll') 'OD.AI.Wpf' $candidate 'lib/net10.0-windows*/OD.AI.Wpf.dll'
    } | Set-Content -LiteralPath (Join-Path $reports 'installed-identities.txt')
    foreach ($project in $solution.Solution.Project) {
        $name = [IO.Path]::GetFileNameWithoutExtension($project.Path)
        if (!$name.EndsWith('Probe', [StringComparison]::Ordinal)) { continue }
        $framework = if ($name -eq 'OD.AI.MafProbe') { 'net10.0-windows' } else { 'net10.0' }
        $assembly = Join-Path $testRoot "$name/bin/Release/$framework/$name.dll"
        Invoke-DotNet "$name.txt" @($assembly)
    }
}

function Test-Lifecycle {
    $directory = Join-Path $output 'lifecycle'
    $cache = Join-Path $output 'lifecycle-cache'
    if (Test-Path -LiteralPath $cache) { throw 'Use a new output directory for an independent lifecycle check.' }
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    $project = Join-Path $directory 'ProfileLifecycle.csproj'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ProfileLifecycle.cs') -Destination $directory
    $profile = Join-Path $directory 'profiles.json'
    $fixtureHash = $null
    foreach ($stage in @(@('initialize', $previous), @('upgrade', $candidate), @('rollback', $previous))) {
        $phase, $version = $stage
        @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <DisableWinExeOutputInference>true</DisableWinExeOutputInference>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="OD.AI" Version="[$version]" />
    <PackageReference Include="OD.AI.Wpf" Version="[$version]" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
        Restore-Consumer $project $cache "$phase-restore.txt"
        $assets = Join-Path $directory 'obj/project.assets.json'
        Assert-PackageGraph $assets $cache $version -Wpf | Set-Content -LiteralPath (Join-Path $reports "$phase-graph.txt")
        Copy-Item -LiteralPath (Join-Path $directory 'packages.lock.json') -Destination (Join-Path $reports "$phase-lock.json")
        Invoke-DotNet "$phase-build.txt" @('build', $project, '-c', 'Release', '--no-restore', '-m:1')
        $binary = Join-Path $directory 'bin/Release/net10.0-windows'
        & {
            Assert-PackageFile (Join-Path $binary 'OD.AI.dll') 'OD.AI' $version 'lib/net10.0/OD.AI.dll'
            Assert-PackageFile (Join-Path $binary 'OD.AI.Wpf.dll') 'OD.AI.Wpf' $version 'lib/net10.0-windows*/OD.AI.Wpf.dll'
        } | Set-Content -LiteralPath (Join-Path $reports "$phase-identities.txt")
        Invoke-DotNet "$phase-run.txt" @((Join-Path $binary 'ProfileLifecycle.dll'), $phase, $version, $profile)
        $hash = (Get-FileHash -LiteralPath $profile).Hash
        if ($null -eq $fixtureHash) { $fixtureHash = $hash }
        elseif ($hash -ne $fixtureHash) { throw "Profile fixture changed during $phase." }
        "$phase SHA-256 $hash" | Add-Content -LiteralPath (Join-Path $reports 'profile-hashes.txt')
    }
}

function Test-Core {
    $directory = Join-Path $output 'core'
    $cache = Join-Path $output 'core-cache'
    if (Test-Path -LiteralPath $cache) { throw 'Use a new output directory for an independent CLI installation.' }
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    $project = Join-Path $directory 'CoreConsumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="OD.AI" Version="[$candidate]" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
    @'
using System.Reflection;
using Microsoft.Extensions.AI;
using OD.AI;

const string Model = "fixture-ollama";
using IChatClient chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, Model));
if (chat.GetService<ChatClientMetadata>()?.DefaultModelId != Model)
    throw new InvalidOperationException("The installed client did not resolve the requested model.");

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
if (version != args[0])
    throw new InvalidOperationException("The installed assembly version is incorrect.");
Console.WriteLine($"OD.AI {version} acquired an anonymous Ollama client through the installed core package.");
'@ | Set-Content -LiteralPath (Join-Path $directory 'Program.cs') -Encoding utf8
    Restore-Consumer $project $cache 'core-restore.txt'
    Assert-PackageGraph (Join-Path $directory 'obj/project.assets.json') $cache $candidate |
        Set-Content -LiteralPath (Join-Path $reports 'core-graph.txt')
    Invoke-DotNet 'core-build.txt' @('build', $project, '-c', 'Release', '--no-restore', '-m:1')
    $binary = Join-Path $directory 'bin/Release/net10.0'
    Assert-PackageFile (Join-Path $binary 'OD.AI.dll') 'OD.AI' $candidate 'lib/net10.0/OD.AI.dll' |
        Set-Content -LiteralPath (Join-Path $reports 'core-identities.txt')
    Invoke-DotNet 'core-run.txt' @((Join-Path $binary 'CoreConsumer.dll'), $candidate)
}

function Record-Proof {
    $probeLogs = @(Get-ChildItem -LiteralPath $reports -Filter 'OD.AI.*Probe.txt')
    $cases = @($probeLogs | Select-String '^PASS ')
    if ($probeLogs.Count -ne 10 -or $cases.Count -ne 81 -or @($probeLogs | Select-String '^FAIL ').Count -ne 0) {
        throw 'Missing or unsuccessful probe cases.'
    }
    $phases = @(Get-Content -LiteralPath (Join-Path $reports 'profile-hashes.txt'))
    $uniqueHashes = @($phases | ForEach-Object { ($_ -split ' ')[-1] } | Select-Object -Unique)
    if ($phases.Count -ne 3 -or $uniqueHashes.Count -ne 1) { throw 'Unexpected profile hashes.' }

    $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $feed "OD.AI.$candidate.nupkg"))
    try {
        $readme = [IO.StreamReader]::new($archive.GetEntry('Package.md').Open())
        try { $guide = $readme.ReadToEnd() }
        finally { $readme.Dispose() }
    }
    finally { $archive.Dispose() }
    $sections = @('Acquire a client', 'OpenAI API and compatible services', 'Sign in with ChatGPT',
        'Explicit persistent profiles', 'Text embeddings', 'Chat session statistics', 'Guided decisions',
        'Document reranking', 'Speech transcription and synthesis', 'Image generation', 'Extended chat', 'Native Claude')
    foreach ($section in $sections) {
        if ($guide -notmatch ('(?m)^## ' + [regex]::Escape($section) + '\r?$')) { throw "Missing package example: $section." }
    }
    $matrix = Get-Content -LiteralPath (Join-Path $repo 'Specs/009-nuget-release/CANDIDATE-009.md') -Raw
    foreach ($log in $probeLogs) {
        if (!$matrix.Contains($log.Name)) { throw "Missing matrix evidence: $($log.Name)." }
    }
    @(
        "$($probeLogs.Count) probe logs and $($cases.Count) PASS cases.",
        "$($sections.Count) documented example sections verified in the installed .nupkg.",
        'All probe logs are referenced by the release matrix.'
    ) | Set-Content -LiteralPath (Join-Path $reports 'coverage.txt')

    $evidence = @(Get-ChildItem -LiteralPath $feed, $dependencies, $reports -File)
    $evidence += Get-ChildItem -LiteralPath (Join-Path $output 'installed/tests') -Filter 'packages.lock.json' -File -Recurse
    $evidence += Get-Item -LiteralPath (Join-Path $output 'core/packages.lock.json'), (Join-Path $output 'lifecycle/profiles.json'),
        $configuration, (Join-Path $output 'Directory.Build.props'), (Join-Path $output 'Directory.Build.targets')
    $manifest = Join-Path $output 'manifest-sha256.txt'
    $evidence | Sort-Object FullName | ForEach-Object {
        '{0}  {1}' -f (Get-FileHash -LiteralPath $_.FullName).Hash,
            [IO.Path]::GetRelativePath($output, $_.FullName).Replace('\', '/')
    } | Set-Content -LiteralPath $manifest -Encoding utf8
    foreach ($record in Get-Content -LiteralPath $manifest) {
        $expected, $relative = $record -split '  ', 2
        if ((Get-FileHash -LiteralPath (Join-Path $output $relative)).Hash -ne $expected) {
            throw "Evidence hash mismatch: $relative."
        }
    }
    "Verified evidence hashes: $($evidence.Count)."
}

switch ($Step) {
    'Prepare' { Prepare }
    'Installed' { Test-Installed }
    'InstalledProof' { Complete-InstalledProof }
    'Lifecycle' { Test-Lifecycle }
    'Core' { Test-Core }
    'Record' { Record-Proof }
}
