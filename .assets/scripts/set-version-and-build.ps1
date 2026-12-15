<#
.SYNOPSIS
Builds release artifacts for all packages or one paired package family.

.DESCRIPTION
Builds the selected projects in Release and ReleaseLean, then creates one ZIP
per target framework and configuration under artifacts/releases. With no
arguments, all packages use the version reported by GitVersion. Scoped family
builds require an explicit stable three-part version and companion builds use
the published SwiftCollections dependency configured by the companion project.

.PARAMETER PackageFamily
Selects the release unit. Accepted values are All, SwiftCollections, and
SwiftCollections.FixedMathSharp. Standard and Lean packages always release
together within the selected family. The default is All.

.PARAMETER Version
Sets an explicit stable version in X.Y.Z form. It is required for a scoped
family and optional for All. When omitted for All, GitVersion supplies the
version.

.PARAMETER OutputDirectory
ZIP destination relative to the repository root, or an absolute directory.

.EXAMPLE
.\.assets\scripts\set-version-and-build.ps1

Builds all four packages using GitVersion.

.EXAMPLE
.\.assets\scripts\set-version-and-build.ps1 -PackageFamily SwiftCollections.FixedMathSharp -Version 7.1.0

Builds only SwiftCollections.FixedMathSharp and its Lean variant at 7.1.0.

.EXAMPLE
.\.assets\scripts\set-version-and-build.ps1 -PackageFamily SwiftCollections -Version 7.1.0

Builds only SwiftCollections and its Lean variant at 7.1.0.
#>
[CmdletBinding()]
param (
    [ValidateSet("All", "SwiftCollections", "SwiftCollections.FixedMathSharp")]
    [string]$PackageFamily = "All",

    [string]$Version,

    [string]$OutputDirectory = "artifacts/releases"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

. (Join-Path $PSScriptRoot "utilities.ps1")

function Assert-ReleaseOutput {
    param($Directory, $Project, $Metadata, [bool]$Lean, $CoreVersion, $MathVersion)

    $assembly = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $Directory "$Project.dll"))
    if ($assembly.Name -ne $Project -or $assembly.Version.ToString() -ne $Metadata.AssemblySemVer -or
        !(Test-Path -LiteralPath (Join-Path $Directory "$Project.xml") -PathType Leaf)) {
        throw "Expected $Project $($Metadata.AssemblySemVer) and XML documentation in $Directory."
    }

    $deps = Get-Content -LiteralPath (Join-Path $Directory "$Project.deps.json") -Raw | ConvertFrom-Json
    $libraries = $deps.libraries.PSObject.Properties.Name
    if ($libraries -notcontains "$Project/$($Metadata.MajorMinorPatch)" -or $libraries -match 'local-lsf') {
        throw "Unexpected release identity or local dependency in $Directory."
    }

    $suffix = if ($Lean) { '.Lean' } else { '' }
    if (![bool]($libraries -like "Chronicler.Core$suffix/*") -or
        [bool]($libraries -like 'Chronicler.MemoryPackShim/*') -ne $Lean -or
        [bool]($libraries -like 'MemoryPack.Core/*') -eq $Lean) {
        throw "Unexpected serialization dependencies in $Directory."
    }
    if ($Project -eq 'SwiftCollections.FixedMathSharp' -and
        ($libraries -notcontains "FixedMathSharp$suffix/$MathVersion" -or
         $libraries -notcontains "SwiftCollections$suffix/$CoreVersion")) {
        throw "Expected FixedMathSharp$suffix $MathVersion and SwiftCollections$suffix $CoreVersion in $Directory."
    }
}

$plan = Resolve-ReleasePlan -PackageFamily $PackageFamily -Version $Version
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../..')
try {
    if ($plan.UseGitVersion) {
        $json = dotnet-gitversion -output json -nofetch
        if ($LASTEXITCODE -ne 0) { throw 'GitVersion failed.' }
        $metadata = $json | ConvertFrom-Json
        if ($metadata.MajorMinorPatch -notmatch '^\d+\.\d+\.\d+$' -or !$metadata.AssemblySemVer -or
            !$metadata.AssemblySemFileVer -or !$metadata.InformationalVersion) {
            throw 'GitVersion returned incomplete release metadata.'
        }
    } else {
        $metadata = @{
            MajorMinorPatch = $plan.Version
            AssemblySemVer = "$($plan.Version).0"
            AssemblySemFileVer = "$($plan.Version).0"
            InformationalVersion = $plan.Version
        }
    }

    $target = 'SwiftCollections.slnx'
    if ($plan.PackageFamily -ne 'All') {
        $target = "src/$PackageFamily/$PackageFamily.csproj"
    }
    $coreVersion = $metadata.MajorMinorPatch
    if ($plan.Projects -contains 'SwiftCollections.FixedMathSharp') {
        [xml]$companion = Get-Content -Raw -LiteralPath 'src/SwiftCollections.FixedMathSharp/SwiftCollections.FixedMathSharp.csproj'
        if ($plan.UsePublishedSwiftCollections) {
            $coreVersion = $companion.SelectSingleNode('//SwiftCollectionsPackageVersion').InnerText
        }
    }

    # Override development settings for this build only. Keep scoped companion builds on the published core.
    $buildArgs = @(
        '-p:UseLocalLsfStack=false'
        '-p:DisableTransitiveProjectReferences=false'
        "-p:UsePublishedSwiftCollections=$($plan.UsePublishedSwiftCollections)"
        "-p:SwiftCollectionsPackageVersion=$coreVersion"
        '-m:1'
        '-p:BuildInParallel=false'
        "-p:GitVersion_FullSemVer=$($metadata.MajorMinorPatch)"
        "-p:GitVersion_AssemblySemVer=$($metadata.AssemblySemVer)"
        "-p:GitVersion_AssemblySemFileVer=$($metadata.AssemblySemFileVer)"
        "-p:GitVersion_InformationalVersion=$($metadata.InformationalVersion)"
    )

    $artifacts = New-Item -ItemType Directory -Path 'artifacts' -Force
    $stage = New-Item -ItemType Directory -Path (Join-Path $artifacts.FullName ".release-$([guid]::NewGuid())")
    try {
        foreach ($config in 'Release', 'ReleaseLean') {
            $lean = $config -eq 'ReleaseLean'
            $build = Join-Path $stage.FullName $config
            dotnet build $target -c $config --artifacts-path $build "-p:DisableMemoryPack=$lean" @buildArgs
            if ($LASTEXITCODE -ne 0) { throw "$config build failed for $target." }

            $label = $config.ToLowerInvariant()
            $mathVersion = $null
            if ($plan.Projects -contains 'SwiftCollections.FixedMathSharp') {
                $mathId = if ($lean) { 'FixedMathSharp.Lean' } else { 'FixedMathSharp' }
                $mathVersion = $companion.SelectSingleNode("//PackageReference[@Include='$mathId']").GetAttribute('Version')
            }
            foreach ($project in $plan.Projects) {
                foreach ($framework in 'netstandard2.1', 'net10.0') {
                    $directory = Join-Path $build "bin/$project/${label}_$framework"
                    Assert-ReleaseOutput $directory $project $metadata $lean $coreVersion $mathVersion
                    $name = "$project-v$($metadata.MajorMinorPatch)-$framework-$label.zip"
                    [IO.Compression.ZipFile]::CreateFromDirectory($directory, (Join-Path $stage.FullName $name))
                }
            }
        }

        # Finish both profiles before replacing any previous release archives.
        $archives = @(Get-ChildItem -LiteralPath $stage.FullName -File -Filter '*.zip')
        if ($archives.Count -ne 4 * $plan.Projects.Count) { throw "Incomplete archive set for $PackageFamily." }
        $output = New-Item -ItemType Directory -Path $OutputDirectory -Force
        Copy-Item -LiteralPath $archives.FullName -Destination $output.FullName -Force
        Write-Host "Created $($archives.Count) archives for $PackageFamily v$($metadata.MajorMinorPatch) in $($output.FullName)"
    } finally {
        if ($stage.Parent.FullName -eq $artifacts.FullName -and $stage.Name.StartsWith('.release-')) {
            Remove-Item -LiteralPath $stage.FullName -Recurse -Force
        }
    }
} finally {
    Pop-Location
}
