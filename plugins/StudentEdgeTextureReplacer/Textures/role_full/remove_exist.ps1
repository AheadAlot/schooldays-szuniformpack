# Get all PNG files in the current directory
Get-ChildItem -Path . -Filter *.png -File | ForEach-Object {
    # Get file name without extension
    $baseName = [System.IO.Path]::GetFileNameWithoutExtension($_.Name)
    
    # Construct folder path with the same name
    $folderPath = Join-Path -Path $_.DirectoryName -ChildPath $baseName
    
    # Check if a folder with the same name exists
    if (Test-Path -Path $folderPath -PathType Container) {
        # Delete the PNG file
        Remove-Item -Path $_.FullName -Force
        Write-Output "Deleted PNG: $($_.Name)"
    }
}
