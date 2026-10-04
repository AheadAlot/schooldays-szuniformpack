using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PengchengUniform
{
    internal static class ModResources
    {
        // Use the official loader's startup snapshot: its paths have already passed the enabled-mod filter.
        // Reflection avoids shipping or directly referencing the preloader patcher assembly.
        public static IEnumerable<string> FindRoots(string pluginLocation, Action<string> warning)
        {
            List<string> pluginDirs = new List<string> { Path.GetDirectoryName(pluginLocation) };
            try
            {
                Type manager = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("BepInEx.MultiFolderLoader.ModManager", false))
                    .FirstOrDefault(t => t != null);
                MethodInfo getDirs = manager == null ? null : manager.GetMethod("GetPluginDirs", BindingFlags.Public | BindingFlags.Static);
                if (getDirs == null)
                    warning("Official MultiFolderLoader path API unavailable; only DLL-local texture packs will be read.");
                else
                    pluginDirs.AddRange((IEnumerable<string>)getDirs.Invoke(null, null));
            }
            catch (Exception ex) { warning("Cannot query enabled mod resource paths: " + ex.Message); }
            return pluginDirs.Where(p => !string.IsNullOrEmpty(p))
                .Select(p => Path.Combine(p, "PengchengUniform", "Textures"))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }
}
