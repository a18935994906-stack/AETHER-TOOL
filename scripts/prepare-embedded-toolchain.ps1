param(
    [string]$SourceRoot = (Join-Path $PSScriptRoot "..\build-tools"),
    [string]$DestinationRoot = (Join-Path $PSScriptRoot "..\Aether.Tool\Assets\EmbeddedToolchain")
)

$ErrorActionPreference = "Stop"
$SourceRoot = [System.IO.Path]::GetFullPath($SourceRoot)
$DestinationRoot = [System.IO.Path]::GetFullPath($DestinationRoot)

if (Test-Path -LiteralPath $DestinationRoot) {
    Get-ChildItem -LiteralPath $DestinationRoot -Force | Remove-Item -Recurse -Force
} else {
    New-Item -ItemType Directory -Path $DestinationRoot -Force | Out-Null
}

$toolDefinitions = @(
    @{ Id = "adb"; Executable = "adb.exe" },
    @{ Id = "fastboot"; Executable = "fastboot.exe" },
    @{ Id = "qdl"; Executable = "qdl.exe" }
)

$tools = [ordered]@{}
foreach ($definition in $toolDefinitions) {
    $sourceDirectory = Join-Path $SourceRoot $definition.Id
    if (-not (Test-Path -LiteralPath $sourceDirectory -PathType Container)) {
        continue
    }

    $files = @(Get-ChildItem -LiteralPath $sourceDirectory -File -Force)
    if ($files.Count -eq 0) {
        throw "Tool source directory is empty: $sourceDirectory"
    }
    if (@($files | Where-Object { $_.Name -eq $definition.Executable }).Count -ne 1) {
        throw "Tool package '$($definition.Id)' must contain $($definition.Executable)."
    }
    if (@($files | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -gt 0) {
        throw "Reparse points are not accepted in tool package: $sourceDirectory"
    }

    $destinationDirectory = Join-Path $DestinationRoot $definition.Id
    New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
    $manifestFiles = @()

    foreach ($file in ($files | Sort-Object Name)) {
        if ($file.Name -match '[/\\:]' -or $file.Name -in @(".", "..")) {
            throw "Unsafe tool filename: $($file.Name)"
        }

        $destination = Join-Path $destinationDirectory $file.Name
        Copy-Item -LiteralPath $file.FullName -Destination $destination
        $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $destination).Hash.ToLowerInvariant()
        $manifestFiles += [ordered]@{
            name = $file.Name
            resource = "Aether.Toolchain.$($definition.Id).$($file.Name)"
            sha256 = $hash
        }
    }

    $tools[$definition.Id] = [ordered]@{
        executable = $definition.Executable
        files = $manifestFiles
    }
}

$manifest = [ordered]@{
    schemaVersion = 1
    toolchainVersion = "0.1.0"
    tools = $tools
}
$manifestPath = Join-Path $DestinationRoot "manifest.json"
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding utf8

Write-Host "Embedded toolchain staged:"
foreach ($toolId in $tools.Keys) {
    Write-Host " - $toolId ($($tools[$toolId].files.Count) files)"
}
if ($tools.Count -eq 0) {
    Write-Warning "No approved tool binaries were staged. The EXE will build, but device tools remain unavailable."
}
