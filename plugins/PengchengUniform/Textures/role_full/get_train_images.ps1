# Get the directory where the script is located
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Define target folder path
$targetDir = Join-Path $scriptDir "train"

# Create target folder if it does not exist
if (-not (Test-Path $targetDir)) {
    New-Item -ItemType Directory -Path $targetDir | Out-Null
}

# Define target file name
$fileName = "鹏城校服包-普通校服.png"

# Initialize counter starting from 0
$index = 0

# Recursively search and sort results for stable order
Get-ChildItem -Path (Get-Location) -Recurse -File -Filter $fileName |
Sort-Object FullName |
ForEach-Object {
    # Build destination file name like 0.png, 1.png, ...
    $destName = "{0}{1}" -f $index, $_.Extension
    $destPath = Join-Path $targetDir $destName

    # Copy file
    Copy-Item $_.FullName -Destination $destPath

    # Increment counter
    $index++
}
