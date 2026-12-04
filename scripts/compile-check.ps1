<#
.SYNOPSIS
    Type-checks the Unity-side C# without opening Unity.
.DESCRIPTION
    Builds every Assets asmdef from current sources with its declared references,
    then the predefined runtime and editor assemblies. Package binaries still
    require an imported Library. This is a type check, not a test run or a
    substitute for opening the editor; it cannot see prefab or scene wiring.
.PARAMETER ShowAll
    Show the full compiler output rather than just errors.
.PARAMETER RepoRoot
    Project to check; defaults to this script's repository.
#>
[CmdletBinding()]
param(
    [switch]$ShowAll,
    [string]$RepoRoot
)

$ErrorActionPreference = 'Stop'
if (-not $RepoRoot) { $RepoRoot = Split-Path -Parent $PSScriptRoot }
$RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path
$AssetsDir = Join-Path $RepoRoot 'Assets'

# Unity defines these from Player Settings > Active Input Handling (0 legacy, 1 new, 2 both).
$inputHandler = 1
$projectSettings = Join-Path $RepoRoot "ProjectSettings/ProjectSettings.asset"
if ((Get-Content -LiteralPath $projectSettings -Raw) -match 'activeInputHandler: (\d)') { $inputHandler = [int]$Matches[1] }
$inputDefines = @()
if ($inputHandler -ne 0) { $inputDefines += "ENABLE_INPUT_SYSTEM" }
if ($inputHandler -ne 1) { $inputDefines += "ENABLE_LEGACY_INPUT_MANAGER" }
Write-Host '=============================='
Write-Host ' Unity compile check'
Write-Host '=============================='

function Add-Refs {
    param($Table, $Files)
    foreach ($f in $Files) {
        if (-not $Table.Contains($f.Name)) { $Table[$f.Name] = $f.FullName }
    }
}

function Visit-Assembly {
    param([string]$Name, [string[]]$Trail)
    if ($visit[$Name] -eq 'done') { return }
    if ($visit[$Name] -eq 'active') {
        throw "Assembly dependency cycle: $(($Trail + $Name) -join ' -> ')"
    }
    $visit[$Name] = 'active'
    foreach ($dependency in $assemblies[$Name].References) {
        if ($assemblies.Contains($dependency)) {
            Visit-Assembly $dependency ($Trail + $Name)
        } elseif (-not $external.Contains($dependency + '.dll')) {
            throw "${Name}: declared reference '$dependency' could not be resolved."
        }
    }
    $visit[$Name] = 'done'
    $order.Add($Name)
}

function Build-Assembly {
    param($Assembly, $References)
    $name = $Assembly.Name
    $dir = Join-Path $workDir $name
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $escapedName = [System.Security.SecurityElement]::Escape($name)
    $defines = 'UNITY_6000_0_OR_NEWER'
    foreach ($d in $inputDefines) { $defines += ";$d" }
    if ($Assembly.Editor) { $defines += ';UNITY_EDITOR' }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine(@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <EnableDefaultItems>false</EnableDefaultItems>
    <AssemblyName>$escapedName</AssemblyName>
    <DefineConstants>$defines</DefineConstants>
    <ProduceReferenceAssembly>false</ProduceReferenceAssembly>
    <FindDependenciesOfExternallyResolvedReferences>false</FindDependenciesOfExternallyResolvedReferences>
    <NoWarn>CS0169;CS0414;CS0649;CS0108;CS0114;CS0162;CS0219;CS1591;CS0436;CS0067</NoWarn>
  </PropertyGroup>
  <ItemGroup>
"@)
    foreach ($source in $Assembly.Sources) {
        $escaped = [System.Security.SecurityElement]::Escape($source)
        [void]$sb.AppendLine("    <Compile Include=`"$escaped`" />")
    }
    foreach ($ref in $References.Keys) {
        $escaped = [System.Security.SecurityElement]::Escape($References[$ref])
        $alias = [System.Security.SecurityElement]::Escape([IO.Path]::GetFileNameWithoutExtension($ref))
        # Do not let MSBuild discover undeclared dependencies beside a fresh DLL.
        [void]$sb.AppendLine("    <Reference Include=`"$alias`"><HintPath>$escaped</HintPath><Private>false</Private><ExternallyResolved>true</ExternallyResolved></Reference>")
    }
    [void]$sb.AppendLine('  </ItemGroup></Project>')
    $project = Join-Path $dir 'CompileCheck.csproj'
    Set-Content -LiteralPath $project -Value $sb.ToString() -Encoding UTF8
    $output = & dotnet build $project -v q --nologo 2>&1
    $succeeded = $LASTEXITCODE -eq 0
    if ($ShowAll) { $output | ForEach-Object { Write-Host $_ } }
    if ($succeeded) {
        Write-Host "${name}: clean" -ForegroundColor Green
        $built[$name] = Join-Path $dir "bin/Debug/netstandard2.1/$name.dll"
    } else {
        Write-Host "${name}: failed" -ForegroundColor Red
        $errors = @($output | Where-Object { $_ -match ': error ' } | Sort-Object -Unique)
        if ($errors.Count -eq 0 -and -not $ShowAll) { $output | ForEach-Object { Write-Host $_ } }
        foreach ($errorLine in $errors) {
            $line = "$errorLine" -replace [regex]::Escape($RepoRoot + '\'), ''
            Write-Host ($line -replace '\s+\[[^\r\n]*\.csproj\]$', '') -ForegroundColor Red
        }
    }
    return $succeeded
}

$workDir = Join-Path ([IO.Path]::GetTempPath()) ('NodeWarCompileCheck-' + [guid]::NewGuid().ToString('N'))
$failed = $false
try {
    $versionFile = Join-Path $RepoRoot 'ProjectSettings/ProjectVersion.txt'
    $versionLine = Get-Content -LiteralPath $versionFile | Where-Object { $_ -match '^m_EditorVersion:' }
    $unityVersion = ($versionLine -split ':\s*')[1].Trim()
    $managed = "C:/Program Files/Unity/Hub/Editor/$unityVersion/Editor/Data/Managed"
    if (-not (Test-Path $managed)) { throw "Unity $unityVersion not found at $managed" }
    Write-Host "Unity:   $unityVersion"

    $assemblies = [ordered]@{}
    $guids = @{}
    $asmdefs = @(Get-ChildItem $AssetsDir -Recurse -Filter '*.asmdef' -File | Sort-Object FullName)
    foreach ($file in $asmdefs) {
        $definition = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
        $name = $definition.name
        if ($assemblies.Contains($name)) { throw "Duplicate assembly name: $name" }
        $assemblies[$name] = [pscustomobject]@{
            Name = $name
            Directory = $file.DirectoryName
            References = @($definition.references)
            PrecompiledReferences = @(if ($definition.overrideReferences) { $definition.precompiledReferences })
            NoEngine = [bool]$definition.noEngineReferences
            Editor = ($definition.includePlatforms -contains 'Editor' -and @($definition.includePlatforms).Count -eq 1)
            TestAssembly = @($definition.optionalUnityReferences) -contains 'TestAssemblies'
            Sources = New-Object 'System.Collections.Generic.List[string]'
        }
        if (Test-Path ($file.FullName + '.meta')) {
            $guidLine = Get-Content -LiteralPath ($file.FullName + '.meta') | Where-Object { $_ -match '^guid:' }
            if ($guidLine) { $guids[($guidLine -split ':\s*')[1].Trim()] = $name }
        }
    }
    foreach ($assembly in $assemblies.Values) {
        $assembly.References = @(foreach ($reference in $assembly.References) {
            if (-not $reference) { continue }
            if ($reference.StartsWith('GUID:')) {
                $guid = $reference.Substring(5)
                if (-not $guids.ContainsKey($guid)) { throw "$($assembly.Name): unresolved asmdef GUID $guid" }
                $guids[$guid]
            } else { $reference }
        })
    }

    $runtime = [pscustomobject]@{ Name = 'Assembly-CSharp'; Editor = $false; Sources = New-Object 'System.Collections.Generic.List[string]' }
    $editor = [pscustomobject]@{ Name = 'Assembly-CSharp-Editor'; Editor = $true; Sources = New-Object 'System.Collections.Generic.List[string]' }
    $sep = [IO.Path]::DirectorySeparatorChar
    $pluginsDir = Join-Path $AssetsDir 'Plugins'
    $sourceRoots = @($assemblies.Values | ForEach-Object {
        [pscustomobject]@{ Directory = $_.Directory; Assembly = $_ }
    })
    foreach ($file in @(Get-ChildItem $AssetsDir -Recurse -Filter '*.asmref' -File)) {
        $reference = (Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json).reference
        if ($reference -and $reference.StartsWith('GUID:')) {
            $guid = $reference.Substring(5)
            if (-not $guids.ContainsKey($guid)) { throw "$($file.FullName): unresolved asmref GUID $guid" }
            $reference = $guids[$guid]
        }
        if (-not $reference -or -not $assemblies.Contains($reference)) {
            throw "$($file.FullName): asmref target '$reference' could not be resolved."
        }
        $sourceRoots += [pscustomobject]@{ Directory = $file.DirectoryName; Assembly = $assemblies[$reference] }
    }
    $owners = @($sourceRoots | Sort-Object { $_.Directory.Length } -Descending)
    $sources = @(Get-ChildItem $AssetsDir -Recurse -Filter '*.cs' -File)
    foreach ($source in $sources) {
        $owner = $null
        foreach ($candidate in $owners) {
            if ($source.FullName.StartsWith($candidate.Directory + $sep, [StringComparison]::OrdinalIgnoreCase)) {
                $owner = $candidate.Assembly
                break
            }
        }
        if ($owner) { $owner.Sources.Add($source.FullName) }
        elseif ($source.FullName.StartsWith($pluginsDir + $sep, [StringComparison]::OrdinalIgnoreCase)) { continue }
        elseif ($source.FullName -match '[\\/]Editor[\\/]') { $editor.Sources.Add($source.FullName) }
        else { $runtime.Sources.Add($source.FullName) }
    }
    Write-Host "Sources: $($sources.Count) .cs file(s)"

    $external = [ordered]@{}
    $scriptAssemblies = Join-Path $RepoRoot 'Library/ScriptAssemblies'
    if (Test-Path $scriptAssemblies) {
        Add-Refs $external (Get-ChildItem $scriptAssemblies -Filter '*.dll' -File)
    }
    if (Test-Path $pluginsDir) { Add-Refs $external (Get-ChildItem $pluginsDir -Recurse -Filter '*.dll' -File) }
    $packageCache = Join-Path $RepoRoot 'Library/PackageCache'
    if (Test-Path $packageCache) { Add-Refs $external (Get-ChildItem $packageCache -Recurse -Filter '*.dll' -File) }
    $precompiled = [ordered]@{}
    Add-Refs $precompiled (Get-ChildItem $AssetsDir -Recurse -Filter '*.dll' -File)
    if (Test-Path $packageCache) { Add-Refs $precompiled (Get-ChildItem $packageCache -Recurse -Filter '*.dll' -File) }
    # Even stale project assemblies absent from this branch must never become package references.
    foreach ($key in @($external.Keys)) {
        if ($key -like 'Assembly-CSharp*.dll' -or $key -like 'NodeWar.*' -or $assemblies.Contains([IO.Path]::GetFileNameWithoutExtension($key))) {
            $external.Remove($key)
        }
    }
    $engine = [ordered]@{}
    $editorEngine = [ordered]@{}
    Add-Refs $engine (Get-ChildItem (Join-Path $managed 'UnityEngine') -Filter 'UnityEngine*.dll' -File)
    Add-Refs $engine (Get-Item (Join-Path $managed 'UnityEngine.dll'))
    Add-Refs $editorEngine (Get-ChildItem (Join-Path $managed 'UnityEngine') -Filter 'UnityEditor*.dll' -File)
    Add-Refs $editorEngine (Get-ChildItem $managed -Filter 'UnityEditor*.dll' -File)
    foreach ($table in @($engine, $editorEngine)) {
        foreach ($key in $table.Keys) { if (-not $external.Contains($key)) { $external[$key] = $table[$key] } }
    }
    Write-Host "Refs:    $($external.Count) assembly/assemblies"
    Write-Host ''

    $visit = @{}
    $order = New-Object 'System.Collections.Generic.List[string]'
    foreach ($name in $assemblies.Keys) { Visit-Assembly $name @() }
    $built = @{}
    foreach ($name in $order) {
        $assembly = $assemblies[$name]
        $refs = [ordered]@{}
        foreach ($reference in $assembly.PrecompiledReferences) {
            if (-not $precompiled.Contains($reference)) {
                throw "${name}: declared precompiled reference '$reference' could not be resolved under Assets or Library/PackageCache."
            }
            $refs[$reference] = $precompiled[$reference]
        }
        if (-not $assembly.NoEngine) {
            foreach ($key in $engine.Keys) { $refs[$key] = $engine[$key] }
            if ($assembly.Editor) { foreach ($key in $editorEngine.Keys) { $refs[$key] = $editorEngine[$key] } }
        }
        $blocked = @($assembly.References | Where-Object { $assemblies.Contains($_) -and -not $built.ContainsKey($_) })
        if ($blocked.Count) {
            Write-Host "${name}: failed (dependency failed: $($blocked -join ', '))" -ForegroundColor Red
            $failed = $true
            continue
        }
        foreach ($reference in $assembly.References) {
            if ($assemblies.Contains($reference)) { $refs[$reference + '.dll'] = $built[$reference] }
            else { $refs[$reference + '.dll'] = $external[$reference + '.dll'] }
        }
        if ($assembly.TestAssembly) {
            foreach ($reference in @('nunit.framework', 'UnityEngine.TestRunner', 'UnityEditor.TestRunner')) {
                if (-not $external.Contains($reference + '.dll')) { throw "${name}: missing test assembly $reference" }
                $refs[$reference + '.dll'] = $external[$reference + '.dll']
            }
        }
        if (-not (Build-Assembly $assembly $refs)) { $failed = $true }
    }
    foreach ($assembly in @($runtime, $editor)) {
        $refs = [ordered]@{}
        foreach ($key in $external.Keys) {
            if (-not $assembly.Editor -and ($key -match 'Editor' -or $editorEngine.Contains($key))) { continue }
            $refs[$key] = $external[$key]
        }
        foreach ($name in $built.Keys) {
            if ($name -eq 'Assembly-CSharp-Editor') { continue }
            if (-not $assembly.Editor -and $assemblies.Contains($name) -and $assemblies[$name].Editor) { continue }
            $refs[$name + '.dll'] = $built[$name]
        }
        if (-not (Build-Assembly $assembly $refs)) { $failed = $true }
    }
} catch {
    Write-Host $_ -ForegroundColor Red
    $failed = $true
} finally {
    if (Test-Path -LiteralPath $workDir) {
        # This path is created above from the temp root plus a unique run ID.
        Remove-Item -LiteralPath $workDir -Recurse -Force
    }
}
Write-Host ''
if ($failed) { Write-Host 'Compile errors above.' -ForegroundColor Red }
else { Write-Host 'Compiles clean.' -ForegroundColor Green }
Write-Host ''
Write-Host 'This is a type check, not a test run and not a substitute for'
Write-Host 'opening the editor. It cannot see prefab or scene wiring.'
if ($failed) { exit 1 }
exit 0
