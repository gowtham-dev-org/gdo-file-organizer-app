# Build, test and package a portable Windows x64 release.
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'gdo-file-organizer-app/gdo-file-organizer-app.csproj'
    $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
    if ($version -notmatch '^[1-9][0-9]{3}\.[1-9][0-9]*$') {
        throw 'Use YYYY.release for Version, for example 2026.1.'
    }
    $name = "gdo-file-organizer-app-v$version-win-x64"
    $output = Join-Path $PSScriptRoot '.artifacts/releases'
    $stage = Join-Path $output ([guid]::NewGuid().ToString())
    $zip = Join-Path $output "$name.zip"

    dotnet test gdo-file-organizer-app.sln -c Release --artifacts-path .artifacts
    if ($LASTEXITCODE -ne 0) { throw 'Release tests failed.' }

    dotnet publish $project -c Release -r win-x64 --self-contained true --artifacts-path .artifacts -o $stage -p:DebugType=None
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

    $info = (Get-Item "$stage/gdo-file-organizer-app.exe").VersionInfo
    if ($info.ProductVersion -ne $version -or $info.FileVersion -ne "$version.0.0") {
        throw 'Published executable version differs from the project version.'
    }
    Compress-Archive -Path "$stage/*" -DestinationPath $zip -Force
    Write-Host "Share this archive: $zip"
    Write-Host "Unpacked application: $stage"
}
finally {
    Pop-Location
}
