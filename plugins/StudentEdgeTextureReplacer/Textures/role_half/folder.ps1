# Get all PNG files in the current directory
$pngFiles = Get-ChildItem -Path . -Filter *.png -File

foreach ($file in $pngFiles) {
    # Extract filename without extension
    $folderName = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)

    # Create folder if it does not exist
    if (!(Test-Path -Path $folderName)) {
        New-Item -ItemType Directory -Path $folderName | Out-Null
    }

    # Move the PNG file into the corresponding folder
    Move-Item -Path $file.FullName -Destination (Join-Path $folderName $file.Name)
}
