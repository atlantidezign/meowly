# Generates tools\public.local.props: the list of skin folders left OUT of the public build
# (every skin whose "categories" has none of the ones in tools\public_categories.txt).
# Called by publish.cmd for the normal build. The skins stay untouched in git.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$pub = @(Get-Content (Join-Path $PSScriptRoot 'public_categories.txt') | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
$out = @()
$kept = 0
foreach ($d in Get-ChildItem (Join-Path $root 'assets\skin') -Directory) {
    $p = Join-Path $d.FullName 'skin.json'
    if (-not (Test-Path $p)) { continue }
    $j = Get-Content $p -Raw -Encoding UTF8 | ConvertFrom-Json
    $cats = @($j.categories | Where-Object { $_ } | ForEach-Object { "$_".Trim().ToLowerInvariant() })
    if ($d.Name -eq 'default' -or ($cats | Where-Object { $pub -contains $_ })) { $kept++ } else { $out += $d.Name }
}
$xml = "<Project>`r`n  <PropertyGroup><PublicExcludeSkins>" + ($out -join ';') + "</PublicExcludeSkins></PropertyGroup>`r`n</Project>`r`n"
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot 'public.local.props'), $xml, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Public build: $kept skins included, $($out.Count) left out."
