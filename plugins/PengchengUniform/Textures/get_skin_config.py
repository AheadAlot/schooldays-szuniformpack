import os
import json
import argparse
from datetime import datetime


def get_target_filename(mode):
    mapping = {
        "normal": "鹏城校服包-普通校服",
        "summer-formal": "鹏城校服包-夏季礼服",
        "winter-formal": "鹏城校服包-冬季礼服",
    }
    return mapping[mode]



def get_output_filename(mode):
    mapping = {
        "normal": "鹏城校服包-普通校服skin_config.json",
        "summer-formal": "鹏城校服包-夏季礼服skin_config.json",
        "winter-formal": "鹏城校服包-冬季礼服skin_config.json",
    }
    return mapping[mode]



def collect_skin_config_from_parent(parent_dir, key_suffix, mode):
    skin_config = {}

    if not os.path.isdir(parent_dir):
        return skin_config

    primary_name = get_target_filename(mode)
    fallback_name = "鹏城校服包-普通校服"

    for item in sorted(os.listdir(parent_dir)):
        item_path = os.path.join(parent_dir, item)

        if not os.path.isdir(item_path):
            continue

        primary_file = os.path.join(item_path, primary_name + ".png")
        fallback_file = os.path.join(item_path, fallback_name + ".png")
        key_name = f"{item}_{key_suffix}"

        if os.path.exists(primary_file):
            skin_config[key_name] = primary_name
        elif os.path.exists(fallback_file):
            skin_config[key_name] = fallback_name

    return skin_config



def generate_skin_config(mode):
    current_dir = os.path.dirname(os.path.abspath(__file__))
    skin_config = {}

    role_full_dir = os.path.join(current_dir, "role_full")
    role_half_dir = os.path.join(current_dir, "role_half")
    l2d_dir = os.path.join(current_dir, "l2d")  # New directory

    skin_config.update(collect_skin_config_from_parent(role_full_dir, "role_full", mode))
    skin_config.update(collect_skin_config_from_parent(role_half_dir, "role_half", mode))
    skin_config.update(collect_skin_config_from_parent(l2d_dir, "l2d", mode))  # New logic

    last_modified = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

    return {
        "Selections": skin_config,
        "LastModified": last_modified,
    }



def process_mode(mode):
    data = generate_skin_config(mode)
    output_file = os.path.join(os.path.dirname(os.path.abspath(__file__)), get_output_filename(mode))

    with open(output_file, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)

    print(f"{output_file} generated.")



def main():
    parser = argparse.ArgumentParser(description="Generate skin_config JSON")
    parser.add_argument(
        "--mode",
        choices=["normal", "summer-formal", "winter-formal", "all"],
        default="all",
        help="Select target file type",
    )

    args = parser.parse_args()

    if args.mode == "all":
        for mode in ["normal", "summer-formal", "winter-formal"]:
            process_mode(mode)
    else:
        process_mode(args.mode)



if __name__ == "__main__":
    main()
