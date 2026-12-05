$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot '..\Assets\SevenDays\Rules\RoundRules.cs')
$script:checks = 0
function Assert-Equal($actual, $expected, [string]$label) {
    if ($actual -cne $expected) {
        throw "FAIL: ${label}. Expected '$expected', got '$actual'."
    }
    $script:checks++
    Write-Output "PASS: $label"
}

$variants = [string[]]@('night light', 'lantern', $null, '')
Assert-Equal ([SevenDays.RoundRules]::Accepts("  NiGHT`t LIGHT  ", $variants)) $true 'case and whitespace normalization'
Assert-Equal ([SevenDays.RoundRules]::Accepts('LANTERN', $variants)) $true 'explicit alternate'
Assert-Equal ([SevenDays.RoundRules]::Accepts('night-light', $variants)) $false 'punctuation is not discarded'
Assert-Equal ([SevenDays.RoundRules]::Accepts('night', $variants)) $false 'no partial matching'
Assert-Equal ([SevenDays.RoundRules]::Accepts(' ', $variants)) $false 'blank rejected despite blank variant'
Assert-Equal ([SevenDays.RoundRules]::Accepts($null, $variants)) $false 'null answer rejected'
Assert-Equal ([SevenDays.RoundRules]::Accepts('lantern', $null)) $false 'null variants rejected'
Assert-Equal ([SevenDays.RoundRules]::Accepts('lantern', [string[]]@())) $false 'empty variants rejected'

# Weights are 1, 5, 1: same-place noise adds; invalid positions and negative noise do not.
$places = [int[]]@(1, 1, -1, 2, 9)
$noise = [int[]]@(3, 1, 99, -20, 99)
$actual = for ($roll = 0; $roll -lt 7; $roll++) {
    [SevenDays.RoundRules]::ChooseHidingPlace($places, $noise, 3, $roll)
}
Assert-Equal ($actual -join ',') '0,1,1,1,1,1,2' 'all weighted tickets including empty and quiet locations'
Assert-Equal ([SevenDays.RoundRules]::ChooseHidingPlace($places, $noise, 3, 7)) 0 'positive roll wraps'
Assert-Equal ([SevenDays.RoundRules]::ChooseHidingPlace($places, $noise, 3, -1)) 2 'negative roll wraps'
Assert-Equal ([SevenDays.RoundRules]::ChooseHidingPlace($places, $noise, 0, 0)) (-1) 'no hiding places'
Assert-Equal ([SevenDays.RoundRules]::ChooseHidingPlace([int[]]@(), [int[]]@(), 4, 3)) 3 'empty roster yields uniform spots'
Assert-Equal ([SevenDays.RoundRules]::ChooseHidingPlace([int[]]@(0), [int[]]@([int]::MaxValue), 2, -1)) 1 'weight total exceeds Int32 without overflow'
$invalidRejected = $false
try {
    [void][SevenDays.RoundRules]::ChooseHidingPlace([int[]]@(0), [int[]]@(), 2, 0)
} catch {
    $invalidRejected = $_.Exception.InnerException -is [ArgumentException]
}
Assert-Equal $invalidRejected $true 'mismatched arrays rejected'
Write-Output "$script:checks checks passed. Rules compiled by Windows PowerShell Add-Type."
