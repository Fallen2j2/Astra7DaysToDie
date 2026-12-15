# Lay out astra-gi.zip on Windows, the same zip tools/make-astra-gi.sh lays out on Linux (which the
# release workflow runs): the foundation's own zip as fetched into foundation/unpacked\ (BepInEx,
# Doorstop's winhttp.dll and doorstop_config.ini, the foundation in BepInEx/plugins/Astra/, their
# licences), plus this plugin in BepInEx/plugins/Astra7DaysToDie/, this repository's astra-gi.toml and
# its LICENSE. Entry names use forward slashes, as the .sh's zip does вЂ” that is what Astra reads.
#
# Usage: powershell -ExecutionPolicy Bypass -File tools\fetch.ps1
#        dotnet build -c Release
#        powershell -ExecutionPolicy Bypass -File tools\make-astra-gi.ps1
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $PSScriptRoot)

$name = "Astra7DaysToDie"
$tfm = (Select-String -Path "$name.csproj" -Pattern "<TargetFramework>(.*)</TargetFramework>").Matches[0].Groups[1].Value
$build = "bin/Release/$tfm"
$foundation = "foundation/unpacked"

foreach ($need in @("$foundation/BepInEx/plugins/Astra/Astra.Unity.dll", "$build/$name.dll",
                    "$build/astra-item.json", "astra-gi.toml", "LICENSE")) {
    if (-not (Test-Path $need)) {
        throw "make-astra-gi.ps1: missing $need`: run tools/fetch.ps1 and 'dotnet build -c Release' first"
    }
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

if (Test-Path astra-gi.zip) { Remove-Item astra-gi.zip -Force }
$zip = [System.IO.Compression.ZipFile]::Open((Join-Path (Get-Location) "astra-gi.zip"),
    [System.IO.Compression.ZipArchiveMode]::Create)
try {
    function Add-Entry([string]$entryName, [string]$sourcePath) {
        $entry = $zip.CreateEntry($entryName, [System.IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = (Get-Item $sourcePath).LastWriteTime
        $out = $entry.Open()
        try { [System.IO.File]::OpenRead($sourcePath).CopyTo($out) } finally { $out.Dispose() }
    }
    function Add-Dir([string]$entryName) {
        $null = $zip.CreateEntry($entryName)
    }

    # The foundation's zip, everything it carries except its own astra-gi.toml (ours replaces it).
    $root = (Resolve-Path $foundation).Path
    foreach ($dir in Get-ChildItem $root -Recurse -Directory) {
        $rel = $dir.FullName.Substring($root.Length + 1).Replace('\', '/')
        Add-Dir "$rel/"
    }
    foreach ($file in Get-ChildItem $root -Recurse -File) {
        $rel = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
        if ($rel -eq "astra-gi.toml") { continue }
        Add-Entry $rel $file.FullName
    }

    # This plugin beside the foundation, and this repository's manifest and licence.
    $have = @{}
    foreach ($e in $zip.Entries) { $have[$e.FullName] = $true }
    if (-not $have.ContainsKey("BepInEx/plugins/$name/")) { Add-Dir "BepInEx/plugins/$name/" }
    Add-Entry "BepInEx/plugins/$name/$name.dll" "$build/$name.dll"
    Add-Entry "BepInEx/plugins/$name/astra-item.json" "$build/astra-item.json"

    # Astra Link's declaration: the skill, the context and the tool and event schemas, at the paths
    # astra-gi.toml's [integration.link] names (astra/...), so Astra finds each file where it looks.
    $linkRoot = (Resolve-Path "astra").Path
    foreach ($dir in Get-ChildItem $linkRoot -Recurse -Directory) {
        $rel = "astra/" + $dir.FullName.Substring($linkRoot.Length + 1).Replace('\', '/')
        Add-Dir "$rel/"
    }
    foreach ($file in Get-ChildItem $linkRoot -Recurse -File) {
        $rel = "astra/" + $file.FullName.Substring($linkRoot.Length + 1).Replace('\', '/')
        Add-Entry $rel $file.FullName
    }

    Add-Entry "astra-gi.toml" "astra-gi.toml"
    Add-Entry "licenses/$name-LICENSE.txt" "LICENSE"
}
finally { $zip.Dispose() }

$hash = (Get-FileHash astra-gi.zip -Algorithm SHA256).Hash.ToLower()
$written = [System.IO.Compression.ZipFile]::OpenRead((Join-Path (Get-Location) "astra-gi.zip"))
try { $count = $written.Entries.Count } finally { $written.Dispose() }
Write-Output "wrote $(Join-Path (Get-Location) 'astra-gi.zip') ($count entries, sha256 $hash)"
