import os
import json

# Load PersonCfg.json
with open("PersonCfg.json", "r", encoding="utf-8") as f:
    data = json.load(f)

# Get all png filenames (without extension)
png_names = {
    os.path.splitext(filename)[0]
    for filename in os.listdir(".")
    if filename.lower().endswith(".png")
}

matched_names = set()

# Iterate over all persons
for person in data.values():
    name = person.get("name")

    # Collect url and url2 lists safely
    urls = person.get("url", []) or []
    urls2 = person.get("url2", []) or []

    # Check if any png name matches url/url2
    if any(u in png_names for u in urls) or any(u in png_names for u in urls2):
        if name:
            matched_names.add(name)

# Read existing names from names.txt to avoid duplicates
existing_names = set()
if os.path.exists("names.txt"):
    with open("names.txt", "r", encoding="utf-8") as f:
        for line in f:
            line = line.strip()
            if line.startswith("- "):
                existing_names.add(line[2:])

# Append only new names to names.txt
with open("names.txt", "a", encoding="utf-8") as f:
    for name in sorted(matched_names):
        if name not in existing_names:
            f.write(f"- {name}\n")
