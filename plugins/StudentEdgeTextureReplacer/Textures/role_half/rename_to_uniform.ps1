# Get all .png files in subdirectories of the current directory
Get-ChildItem -Path . -Recurse -Filter *.png -File | ForEach-Object {
    $directory = $_.DirectoryName
    $newName = "鹏城校服包-普通校服.png"
    $newPath = Join-Path $directory $newName

    # Check if target file already exists
    if (-not (Test-Path $newPath)) {
        Rename-Item -Path $_.FullName -NewName $newName
    } else {
        # Skip if file with same name already exists
        Write-Host "Skipped: $($_.FullName) -> $newName already exists"
    }
}
