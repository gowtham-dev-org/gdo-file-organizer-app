# Build, test and package a portable Windows x64 release.
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'gg-file-organizer/gg-file-organizer.csproj'
    $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
    $name = "GG-File-Organizer-v$version-win-x64"
    $output = Join-Path $PSScriptRoot '.artifacts/releases'
    $stage = Join-Path $output ([guid]::NewGuid().ToString())
    $zip = Join-Path $output "$name.zip"

    dotnet test gg-file-organizer.sln -c Release --artifacts-path .artifacts
    if ($LASTEXITCODE -ne 0) { throw 'Release tests failed.' }

    dotnet publish $project -c Release -r win-x64 --self-contained true --artifacts-path .artifacts -o $stage -p:DebugType=None
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

    if ((Get-Item "$stage/gg-file-organizer.exe").VersionInfo.FileVersion -ne $version) {
        throw 'Published executable version differs from the project version.'
    }
    Compress-Archive -Path "$stage/*" -DestinationPath $zip -Force
    Write-Host "Share this archive: $zip"
    Write-Host "Unpacked application: $stage"
}
finally {
    Pop-Location
}
