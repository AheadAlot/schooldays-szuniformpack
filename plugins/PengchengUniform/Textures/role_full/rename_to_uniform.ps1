# Get all subdirectories in current directory
$folders = Get-ChildItem -Directory

foreach ($folder in $folders) {
    # Construct expected png file path (same name as folder)
    $pngPath = Join-Path $folder.FullName ($folder.Name + ".png")

    # Check if the png file exists
    if (Test-Path $pngPath) {
        # New file name
        $newName = "鹏城校服包-普通校服.png"
        $newPath = Join-Path $folder.FullName $newName

        # Rename file
        Rename-Item -Path $pngPath -NewName $newName -Force

        Write-Output "Renamed: $pngPath -> $newPath"
    }
}
