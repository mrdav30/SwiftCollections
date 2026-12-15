<#
.SYNOPSIS
Resolves package-family plans for local builds and the NuGet workflow.
Assert-NoReleaseTagCollision rejects overlapping same-version tags.
Resolve-ReleasePlan accepts All, SwiftCollections, or
SwiftCollections.FixedMathSharp for local releases. Legacy all-family tag
values may be X.Y.Z, vX.Y.Z, or VX.Y.Z; scoped tags must be
SwiftCollections/vX.Y.Z or SwiftCollections.FixedMathSharp/vX.Y.Z.
#>

function New-ReleasePlan {
    param (
        [Parameter(Mandatory)]
        [string]$PackageFamily,

        [AllowNull()]
        [string]$Version,

        [bool]$UseGitVersion = $false
    )

    switch -CaseSensitive ($PackageFamily) {
        "All" {
            $projects = @("SwiftCollections", "SwiftCollections.FixedMathSharp")
        }
        "SwiftCollections" {
            $projects = @("SwiftCollections")
        }
        "SwiftCollections.FixedMathSharp" {
            $projects = @("SwiftCollections.FixedMathSharp")
        }
        default {
            throw [System.ArgumentException]::new("Unsupported package family '$PackageFamily'.", "PackageFamily")
        }
    }

    [pscustomobject]@{
        PackageFamily = $PackageFamily
        Version = $Version
        UseGitVersion = $UseGitVersion
        UsePublishedSwiftCollections = $PackageFamily -ceq "SwiftCollections.FixedMathSharp"
        Projects = $projects
    }
}

function Resolve-ReleasePlan {
    [CmdletBinding(DefaultParameterSetName = "Local")]
    param (
        [Parameter(Mandatory, ParameterSetName = "Tag")]
        [string]$Tag,

        [Parameter(ParameterSetName = "Local")]
        [string]$PackageFamily = "All",

        [Parameter(ParameterSetName = "Local")]
        [string]$Version
    )

    $stableVersionPattern = '(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)'

    if ($PSCmdlet.ParameterSetName -eq "Local") {
        if (@("All", "SwiftCollections", "SwiftCollections.FixedMathSharp") -cnotcontains $PackageFamily) {
            throw [System.ArgumentException]::new("Unsupported package family '$PackageFamily'.", "PackageFamily")
        }
        if ($PackageFamily -ceq "All" -and [string]::IsNullOrWhiteSpace($Version)) {
            return New-ReleasePlan -PackageFamily "All" -Version $null -UseGitVersion $true
        }
        if ([string]::IsNullOrWhiteSpace($Version)) {
            throw [System.ArgumentException]::new("A stable version is required for a scoped release.", "Version")
        }
        if ($Version -cnotmatch "\A$stableVersionPattern\z") {
            throw [System.ArgumentException]::new("Invalid stable release version '$Version'.", "Version")
        }

        return New-ReleasePlan -PackageFamily $PackageFamily -Version $Version
    }

    if ($Tag -cmatch "\A[vV]?(?<Version>$stableVersionPattern)\z") {
        $resolvedFamily = "All"
    } elseif ($Tag -cmatch "\ASwiftCollections/v(?<Version>$stableVersionPattern)\z") {
        $resolvedFamily = "SwiftCollections"
    } elseif ($Tag -cmatch "\ASwiftCollections\.FixedMathSharp/v(?<Version>$stableVersionPattern)\z") {
        $resolvedFamily = "SwiftCollections.FixedMathSharp"
    } else {
        throw [System.ArgumentException]::new("Unsupported release tag '$Tag'.", "Tag")
    }

    New-ReleasePlan -PackageFamily $resolvedFamily -Version $Matches.Version
}

function Assert-NoReleaseTagCollision {
    param (
        [Parameter(Mandatory)]
        [psobject]$ReleasePlan,

        [Parameter(Mandatory)]
        [string]$CurrentTag,

        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [string[]]$RepositoryTags
    )

    foreach ($repositoryTag in $RepositoryTags) {
        if ($repositoryTag -ceq $CurrentTag) {
            continue
        }

        try {
            $otherPlan = Resolve-ReleasePlan -Tag $repositoryTag
        } catch [System.ArgumentException] {
            continue
        }

        if ($otherPlan.Version -cne $ReleasePlan.Version) {
            continue
        }

        $overlappingProjects = @(
            $ReleasePlan.Projects |
                Where-Object { $otherPlan.Projects -ccontains $_ }
        )
        if ($overlappingProjects.Count -ne 0) {
            throw "Release tag '$CurrentTag' overlaps '$repositoryTag' at version '$($ReleasePlan.Version)' for $($overlappingProjects -join ', ')."
        }
    }
}
