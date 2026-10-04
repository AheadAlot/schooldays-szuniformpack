using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace PengchengUniform
{
    internal static class ConfigMigration
    {
        // Compatibility key only: the retired standalone plugin is never shipped or loaded.
        internal const string PreviousId = "com.aheadalot.studentage.texture-replacer-next";

        internal static void Import(ConfigFile config, ManualLogSource logger)
        {
            if (CopyIfMissing(Path.Combine(Paths.ConfigPath, PreviousId + ".cfg"), config.ConfigFilePath, logger))
                config.Reload();
            CopyIfMissing(Path.Combine(Paths.ConfigPath, PreviousId, "skin_config.json"),
                Path.Combine(Paths.ConfigPath, Plugin.Id, "skin_config.json"), logger);
        }

        private static bool CopyIfMissing(string source, string destination, ManualLogSource logger)
        {
            if (File.Exists(destination) || !File.Exists(source)) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(source, destination);
                logger.LogInfo("已导入已有换肤设置：" + destination);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning("换肤设置迁移失败，原文件已保留：" + ex.Message);
                return false;
            }
        }
    }
}
