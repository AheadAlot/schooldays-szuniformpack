using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace PengchengUniform
{
    public sealed class SkinConfig
    {
        public Dictionary<string, string> Selections = new Dictionary<string, string>();
        public string LastModified;
    }

    public sealed class SkinEntry
    {
        public string Type;
        public string Name;
        public string Key { get { return Name + "_" + Type; } }
        public readonly SortedDictionary<string, string> Skins = new SortedDictionary<string, string>(StringComparer.Ordinal);
    }

    // No Unity dependency: resource indexing and old-format preset compatibility are testable offline.
    public sealed class SkinCatalog
    {
        public const string Original = "默认";
        // Files named *尺寸修复 are unconditional replacements for their own resource and never appear in the UI.
        public const string SizeFixSuffix = "尺寸修复";
        public readonly List<SkinEntry> Entries = new List<SkinEntry>();
        public readonly SortedDictionary<string, SkinConfig> Presets = new SortedDictionary<string, SkinConfig>(StringComparer.Ordinal);
        private readonly Dictionary<string, SkinEntry> entriesByKey = new Dictionary<string, SkinEntry>();
        private readonly Dictionary<string, string> overrides = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> selections = new Dictionary<string, string>();
        private readonly Action<string> warning;

        public SkinCatalog(string root, Action<string> warning) : this(new[] { root }, warning) { }

        public SkinCatalog(IEnumerable<string> roots, Action<string> warning)
        {
            this.warning = warning;
            foreach (string root in roots.Distinct(StringComparer.OrdinalIgnoreCase)) Scan(root);
            Entries.RemoveAll(e => e.Skins.Count == 0);
        }

        private void Scan(string root)
        {
            if (!Directory.Exists(root)) return;
            foreach (string typeDir in Directory.GetDirectories(root).OrderBy(p => p, StringComparer.Ordinal))
            {
                string type = Path.GetFileName(typeDir);
                foreach (string entryDir in Directory.GetDirectories(typeDir).OrderBy(p => p, StringComparer.Ordinal))
                {
                    string entryName = Path.GetFileName(entryDir);
                    SkinEntry entry = GetEntry(type, entryName);
                    foreach (string file in Directory.GetFiles(entryDir, "*.png"))
                    {
                        string name = Path.GetFileNameWithoutExtension(file);
                        if (type != "l2d" && name.EndsWith(SizeFixSuffix, StringComparison.Ordinal))
                            AddOverride(type, entryName, file);
                        else
                            AddSkin(entry, name, file);
                    }
                    if (type == "l2d")
                        foreach (string skinDir in Directory.GetDirectories(entryDir))
                            if (Directory.GetFiles(skinDir, "*.png").Length > 0)
                                AddSkin(entry, Path.GetFileName(skinDir), skinDir);
                }
                if (type != "l2d")
                    foreach (string file in Directory.GetFiles(typeDir, "*.png"))
                    {
                        string name = Path.GetFileNameWithoutExtension(file);
                        AddSkin(GetEntry(type, name), name, file);
                    }
            }
            foreach (string file in Directory.GetFiles(root, "*skin_config.json").OrderBy(p => p, StringComparer.Ordinal))
            {
                try
                {
                    SkinConfig config = ReadConfig(file);
                    if (config.Selections == null) throw new InvalidDataException("Selections is null");
                    string name = Path.GetFileName(file).Replace("skin_config.json", "");
                    if (!Presets.ContainsKey(name)) Presets.Add(name, config);
                    else warning("Duplicate preset ignored (first enabled pack wins): " + file);
                }
                catch (Exception ex) { warning("Cannot read preset " + file + ": " + ex.Message); }
            }
        }

        private void AddSkin(SkinEntry entry, string name, string path)
        {
            if (!entry.Skins.ContainsKey(name)) entry.Skins.Add(name, path);
            else warning("Duplicate skin ignored (first enabled pack wins): " + path);
        }

        private void AddOverride(string type, string name, string path)
        {
            string key = type + "/" + name;
            if (!overrides.ContainsKey(key)) overrides.Add(key, path);
            else warning("Duplicate size fix ignored (first enabled pack wins): " + path);
        }

        // Oversized vanilla families render at this reference height without shipping a size-fix PNG.
        private static readonly Dictionary<string, float> builtInHeights = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            { "role_full/role_male2", 2047f }
        };

        // A size-fix override sets the rendered size for its own resource and its "<name>_*" variants.
        public string SizeFix(string resource)
        {
            foreach (KeyValuePair<string, string> item in overrides)
                if (MatchesFamily(resource, item.Key)) return item.Value;
            return null;
        }

        public float BuiltInHeight(string resource)
        {
            foreach (KeyValuePair<string, float> item in builtInHeights)
                if (MatchesFamily(resource, item.Key)) return item.Value;
            return 0;
        }

        private static bool MatchesFamily(string resource, string key)
        {
            if (string.IsNullOrEmpty(resource)) return false;
            int slash = key.IndexOf('/');
            if (slash <= 0) return false;
            string prefix = key.Substring(0, slash + 1);
            if (!resource.StartsWith(prefix, StringComparison.Ordinal)) return false;
            string name = resource.Substring(prefix.Length);
            if (name.IndexOf('/') >= 0) return false;
            string baseName = key.Substring(prefix.Length);
            return name == baseName || name.StartsWith(baseName + "_", StringComparison.Ordinal);
        }

        private SkinEntry GetEntry(string type, string name)
        {
            string key = name + "_" + type;
            SkinEntry entry;
            if (!entriesByKey.TryGetValue(key, out entry))
            {
                entry = new SkinEntry { Type = type, Name = name };
                entriesByKey.Add(key, entry);
                Entries.Add(entry);
            }
            return entry;
        }

        public string Selected(SkinEntry entry)
        {
            string value;
            return selections.TryGetValue(entry.Key, out value) ? value : Original;
        }

        public void Select(SkinEntry entry, string skin)
        {
            if (skin != Original && !entry.Skins.ContainsKey(skin))
                throw new ArgumentException("Unknown skin: " + skin);
            selections[entry.Key] = skin;
        }

        public void Reset() { selections.Clear(); }

        public void Apply(SkinConfig config)
        {
            if (config == null || config.Selections == null) throw new InvalidDataException("Missing Selections");
            selections.Clear();
            foreach (KeyValuePair<string, string> item in config.Selections)
            {
                SkinEntry entry;
                if (!entriesByKey.TryGetValue(item.Key, out entry)) continue;
                if (item.Value == Original || entry.Skins.ContainsKey(item.Value))
                    selections[item.Key] = item.Value;
                else warning("Unavailable skin ignored: " + item.Key + " = " + item.Value);
            }
        }

        // Compare the effective selections, including partial presets and unavailable assets.
        public bool MatchesPreset(SkinConfig config)
        {
            if (config == null || config.Selections == null || Entries.Count == 0) return false;
            foreach (SkinEntry entry in Entries)
            {
                string expected;
                if (!config.Selections.TryGetValue(entry.Key, out expected) ||
                    (expected != Original && !entry.Skins.ContainsKey(expected))) expected = Original;
                if (Selected(entry) != expected) return false;
            }
            return true;
        }

        public string Resolve(string resource)
        {
            if (string.IsNullOrEmpty(resource) || Path.IsPathRooted(resource)) return null;
            string[] parts = resource.Replace('\\', '/').Split('/');
            if (parts.Length != 2) return null;
            return Resolve(parts[0], parts[1]);
        }

        public string Resolve(string type, string name)
        {
            string fix;
            if (overrides.TryGetValue(type + "/" + name, out fix)) return fix;
            SkinEntry entry;
            string path;
            if (!entriesByKey.TryGetValue(name + "_" + type, out entry)) return null;
            string skin = Selected(entry);
            return skin != Original && entry.Skins.TryGetValue(skin, out path) ? path : null;
        }

        // Flat Live2D skins describe the first atlas only, never overwrite additional atlases.
        public string ResolveL2D(string model, string originalTextureName)
        {
            string path = Resolve("l2d", model);
            if (path == null) return null;
            string atlas = Path.GetFileNameWithoutExtension(originalTextureName ?? "");
            if (File.Exists(path)) return atlas == "texture_00" ? path : null;
            if (!Directory.Exists(path)) return null;
            string file = Directory.GetFiles(path, "*.png").FirstOrDefault(p =>
                string.Equals(Path.GetFileNameWithoutExtension(p), atlas, StringComparison.Ordinal));
            return file;
        }

        public void Load(string path) { Apply(ReadConfig(path)); }
        public static SkinConfig ReadConfig(string path)
        {
            SkinConfig config = JsonConvert.DeserializeObject<SkinConfig>(File.ReadAllText(path));
            if (config == null) throw new InvalidDataException("Empty skin config");
            return config;
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(new SkinConfig {
                Selections = selections, LastModified = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            }, Formatting.Indented));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
    }
}
