using System;
using BepInEx;
using UnityEngine;

namespace PengchengUniform
{
    [BepInPlugin(Id, "鹏城校服包", "1.1.0")]
    [BepInIncompatibility("StudentEdgeTextureReplacer")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "com.aheadalot.studentage.szuniformpack";
        // Plain managed state survives destruction of the bootstrap MonoBehaviour.
        internal static ModRuntime State;

        private void Awake()
        {
            if (State != null) return;
            GameObject host = null;
            try
            {
                ConfigMigration.Import(Config, Logger);
                State = new ModRuntime(Logger, Config, Info.Location);
                State.InstallPatches();
                host = new GameObject("PengchengUniform.RuntimeHost");
                host.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<RuntimeHost>().Initialize(State);
            }
            catch (Exception ex)
            {
                Logger.LogError("鹏城校服包初始化失败：" + ex);
                if (host != null) UnityEngine.Object.Destroy(host);
                if (State != null) State.Dispose();
                State = null;
            }
        }

        private void OnDestroy()
        {
            // StudentAge may unload the scene containing BepInEx's entry object.
            // Only the persistent host owns shutdown and unpatching.
            Logger.LogInfo("[Lifecycle] BepInEx 入口对象已销毁，独立运行时宿主继续工作。");
        }
    }
}
