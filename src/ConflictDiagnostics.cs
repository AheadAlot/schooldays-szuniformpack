using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace PengchengUniform
{
    internal sealed class HookEntry
    {
        internal MethodBase Target;
        internal Patch Patch;
        internal HarmonyPatchType Kind;
        internal string Source;
        internal string DisplayName;
        internal string PluginLabel;
        internal string Key { get { return Target.Module.ModuleVersionId + ":" + Target.MetadataToken + ":" + Kind + ":" + Patch.owner + ":" + Patch.PatchMethod.Module.ModuleVersionId + ":" + Patch.PatchMethod.MetadataToken; } }
    }

    internal sealed class ConflictDiagnostics
    {
        internal List<HookEntry> Scan()
        {
            var result = new List<HookEntry>();
            foreach (MethodBase target in Harmony.GetAllPatchedMethods().ToArray())
            {
                string type = target.DeclaringType == null ? "" : target.DeclaringType.Name;
                // Known portrait entry points, plus lower-level sprite/model/material hooks.
                bool known = type == "UISprite" || type == "L2DModel" ||
                    (type == "CfgExtension" && target.Name == "IsUseImg");
                bool candidate = type.IndexOf("Cubism", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (type == "Image" && target.Name.IndexOf("sprite", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (type == "Material" && target.Name.IndexOf("Texture", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (type == "SpriteRenderer" && target.Name.IndexOf("sprite", StringComparison.OrdinalIgnoreCase) >= 0);
                if (!known && !candidate) continue;
                foreach (HookEntry entry in Entries(target))
                {
                    entry.Source = (known ? "立绘入口" : "底层贴图入口") + "\n" + DescribeSource(entry.Patch, out entry.DisplayName, out entry.PluginLabel);
                    result.Add(entry);
                }
            }
            return result.OrderBy(e => e.Target.DeclaringType.FullName).ThenBy(e => e.Target.Name)
                .ThenBy(e => e.Kind).ThenBy(e => e.Patch.index).ToList();
        }

        internal static IEnumerable<HookEntry> Entries(MethodBase target)
        {
            Patches info = Harmony.GetPatchInfo(target);
            if (info == null) yield break;
            var groups = new[] { info.Prefixes, info.Postfixes, info.Transpilers, info.Finalizers, info.ILManipulators };
            var kinds = new[] { HarmonyPatchType.Prefix, HarmonyPatchType.Postfix, HarmonyPatchType.Transpiler, HarmonyPatchType.Finalizer, HarmonyPatchType.ILManipulator };
            for (int i = 0; i < groups.Length; i++)
                foreach (Patch patch in groups[i])
                    yield return new HookEntry { Target = target, Patch = patch, Kind = kinds[i] };
        }

        internal static void SetPriority(HookEntry entry, int priority)
        {
            if (priority < -10000 || priority > 10000) throw new ArgumentOutOfRangeException("priority", "范围为 -10000 至 10000。");
            HookEntry[] matches = Entries(entry.Target).Where(e => e.Patch.PatchMethod == entry.Patch.PatchMethod).ToArray();
            // Method-based unpatch removes all registrations of this method. Refuse ambiguous cases.
            if (matches.Length != 1 || matches[0].Kind != entry.Kind || matches[0].Patch.owner != entry.Patch.owner)
                throw new InvalidOperationException("补丁已变化或同一方法有多重注册；为避免误删，拒绝调整。请刷新。");
            Patch current = matches[0].Patch;
            if (current.priority != entry.Patch.priority) throw new InvalidOperationException("优先级已变化，请刷新后重试。");
            if (current.priority == priority) return;
            var harmony = new Harmony(current.owner);
            try
            {
                harmony.Unpatch(entry.Target, current.PatchMethod);
                Register(harmony, entry, current, priority);
                HookEntry[] updated = Entries(entry.Target).Where(e => e.Patch.PatchMethod == current.PatchMethod).ToArray();
                if (updated.Length != 1 || updated[0].Patch.priority != priority || updated[0].Patch.owner != current.owner)
                    throw new InvalidOperationException("补丁注册验证失败。");
            }
            catch (Exception failure)
            {
                try
                {
                    harmony.Unpatch(entry.Target, current.PatchMethod);
                    Register(harmony, entry, current, current.priority);
                }
                catch (Exception rollback)
                {
                    throw new InvalidOperationException("调整和回滚均失败，请立即重启游戏。调整：" + failure.Message + "；回滚：" + rollback.Message);
                }
                throw new InvalidOperationException("调整失败，已回滚：" + failure.Message, failure);
            }
        }

        internal static List<HookEntry> SortedGroup(IEnumerable<HookEntry> entries)
        {
            List<HookEntry> group = entries.ToList();
            if (group.Count == 0) return group;
            var methods = PatchProcessor.GetSortedPatchMethods(group[0].Target, group.Select(e => e.Patch).ToArray());
            return group.OrderBy(e => {
                int index = methods.IndexOf(e.Patch.PatchMethod);
                return index < 0 ? int.MaxValue : index;
            }).ToList();
        }

        internal static void Reorder(IList<HookEntry> ordered)
        {
            if (ordered.Count < 2) return;
            if (ordered.Count > 10000) throw new InvalidOperationException("此组 Hook 数量超出排序范围。");
            HookEntry first = ordered[0];
            List<HookEntry> current = Entries(first.Target).Where(e => e.Kind == first.Kind).ToList();
            if (ordered.Any(e => e.Target != first.Target || e.Kind != first.Kind) ||
                ordered.Select(e => e.Key).Distinct().Count() != ordered.Count ||
                current.Count != ordered.Count || current.Any(e => !ordered.Any(o => o.Key == e.Key && o.Patch.priority == e.Patch.priority)))
                throw new InvalidOperationException("Hook 列表已更新，请刷新后排序。");
            // Validate every registration before changing any priority.
            foreach (HookEntry entry in ordered)
                if (Entries(entry.Target).Count(e => e.Patch.PatchMethod == entry.Patch.PatchMethod) != 1)
                    throw new InvalidOperationException("此组存在重复注册的 Hook，无法单独排序。");
            var changed = new List<HookEntry>();
            try
            {
                for (int i = 0; i < ordered.Count; i++)
                {
                    SetPriority(ordered[i], 1000 - i);
                    changed.Add(ordered[i]);
                }
            }
            catch (Exception failure)
            {
                var errors = new List<string>();
                foreach (HookEntry original in changed.AsEnumerable().Reverse())
                {
                    try
                    {
                        HookEntry live = Entries(original.Target).Single(e => e.Key == original.Key);
                        SetPriority(live, original.Patch.priority);
                    }
                    catch (Exception ex) { errors.Add(ex.Message); }
                }
                throw new InvalidOperationException(errors.Count == 0 ? "排序未完成，已恢复：" + failure.Message :
                    "排序恢复失败，请重启游戏：" + failure.Message + "; " + string.Join("; ", errors.ToArray()), failure);
            }
        }

        private static void Register(Harmony harmony, HookEntry entry, Patch patch, int priority)
        {
            var method = new HarmonyMethod(patch.PatchMethod, priority, patch.before, patch.after, patch.debug);
            method.wrapTryCatch = patch.wrapTryCatch;
            method.debugEmitPath = patch.debugEmitPath;
            PatchProcessor processor = harmony.CreateProcessor(entry.Target);
            switch (entry.Kind)
            {
                case HarmonyPatchType.Prefix: processor.AddPrefix(method); break;
                case HarmonyPatchType.Postfix: processor.AddPostfix(method); break;
                case HarmonyPatchType.Transpiler: processor.AddTranspiler(method); break;
                case HarmonyPatchType.Finalizer: processor.AddFinalizer(method); break;
                case HarmonyPatchType.ILManipulator: processor.AddILManipulator(method); break;
                default: throw new NotSupportedException(entry.Kind.ToString());
            }
            processor.Patch();
        }

        private static string DescribeSource(Patch patch, out string displayName, out string pluginLabel)
        {
            Assembly assembly = patch.PatchMethod.DeclaringType.Assembly;
            string location = assembly.IsDynamic ? "" : assembly.Location;
            var plugins = Chainloader.PluginInfos.Values.Where(p =>
                string.Equals(p.Location, location, StringComparison.OrdinalIgnoreCase)).ToArray();
            string plugin = plugins.Length == 0 ? "插件归属未确定；程序集 " + assembly.GetName().Name :
                string.Join(" / ", plugins.Select(p => p.Metadata.Name + " " + p.Metadata.Version + " [" + p.Metadata.GUID + "]").ToArray());
            displayName = plugins.Length == 0 ? assembly.GetName().Name : plugins[0].Metadata.Name;
            pluginLabel = plugin;
            string mod = "本地插件";
            try
            {
                DirectoryInfo dir = string.IsNullOrEmpty(location) ? null : Directory.GetParent(location);
                for (int i = 0; dir != null && i < 8; i++, dir = dir.Parent)
                {
                    string manifest = Path.Combine(dir.FullName, "manifest.json");
                    if (!File.Exists(manifest)) continue;
                    JObject data = JObject.Parse(File.ReadAllText(manifest));
                    string title = (string)data["title"];
                    if (!string.IsNullOrEmpty(title)) displayName = title;
                    mod = title + " | ID=" + (data.SelectToken("metadata.id") ?? (JToken)"未知") + " | " + dir.FullName;
                    break;
                }
            }
            catch (Exception ex) { mod = "来源解析失败：" + ex.Message; }
            return plugin + "\nMod: " + mod + "\nDLL: " + location;
        }
    }
}
