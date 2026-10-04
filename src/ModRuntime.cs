using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Sdk;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PengchengUniform
{
    internal sealed class ModRuntime : IDisposable
    {
        internal TextureRuntime Textures;
        private readonly ManualLogSource logger;
        private readonly ConfigEntry<Key> hotkey;
        private readonly ConfigEntry<bool> disableLive2D;
        internal bool DisableLive2D { get { return disableLive2D.Value; } }
        private readonly SkinCatalog catalog;
        private readonly string statePath;
        private Harmony harmony;
        private SkinPanel panel;
        private bool tickLogged;
        private bool uiFailureLogged;
        private bool disposed;
        private float nextUIAttempt;

        internal ModRuntime(ManualLogSource logger, ConfigFile config, string pluginLocation)
        {
            this.logger = logger;
            hotkey = config.Bind("UI", "ToggleKey", Key.F6, "打开/关闭换肤面板（无屏幕入口按钮）；默认 F6。可在面板内点击快捷键按钮后按新键，立即生效并保存。");
            disableLive2D = config.Bind("General", "DisableLive2D", true,
                "强制禁用 Live2D 模型，使用普通立绘。可在面板内切换并保存；已显示或缓存的角色需重新进入对话，必要时重启游戏。");
            bool preprocess = config.Bind("Textures", "PreprocessLive2D", true,
                "透明像素 RGB 填充白色，减少 Live2D 黑边；修改后重启。").Value;
            string initialPreset = config.Bind("Textures", "InitialPreset", "鹏城校服包-普通校服",
                "首次运行时应用的预设；之后保留玩家的选择。空值表示原版。").Value;
            string[] roots = ModResources.FindRoots(pluginLocation, message => logger.LogWarning(message)).ToArray();
            catalog = new SkinCatalog(roots, message => logger.LogWarning(message));
            statePath = Path.Combine(Paths.ConfigPath, Plugin.Id, "skin_config.json");
            if (File.Exists(statePath))
            {
                try { catalog.Load(statePath); }
                catch (Exception ex) { logger.LogWarning("玩家换肤配置读取失败，保留文件并使用原版：" + ex.Message); }
            }
            else
            {
                SkinConfig preset;
                if (catalog.Presets.TryGetValue(initialPreset, out preset)) catalog.Apply(preset);
                if (catalog.Entries.Count > 0) SaveChoices();
            }
            Textures = new TextureRuntime(catalog, logger, preprocess);
            Log("鹏城校服包运行状态已创建；资源目录：" + string.Join("; ", roots) + "；资源数：" + catalog.Entries.Count);
            if (catalog.Entries.Count == 0) logger.LogWarning("未找到贴图；请启用服装 Mod 并重启。");
        }

        internal void InstallPatches()
        {
            harmony = new Harmony(Plugin.Id);
            try
            {
                // Register explicitly and report actual ownership, rather than treating PatchAll completion as success.
                var spriteMethod = AccessTools.Method(typeof(UISprite), "OnLoadSpriteEnd");
                var modelMethod = AccessTools.Method(typeof(L2DModel), "Init");
                var useImageMethod = AccessTools.Method(typeof(CfgExtension), "IsUseImg",
                    new[] { typeof(Config.PersonCfg), typeof(int), typeof(int) });
                harmony.Patch(spriteMethod, prefix: new HarmonyMethod(typeof(ResourcePatches), "SpritePrefix"));
                harmony.Patch(modelMethod, postfix: new HarmonyMethod(typeof(ResourcePatches), "ModelPostfix"));
                harmony.Patch(useImageMethod, postfix: new HarmonyMethod(typeof(Live2DPatches), "UseImagePostfix"));
                var spriteInfo = Harmony.GetPatchInfo(spriteMethod);
                var modelInfo = Harmony.GetPatchInfo(modelMethod);
                var useImageInfo = Harmony.GetPatchInfo(useImageMethod);
                if (spriteInfo == null || !spriteInfo.Prefixes.Any(p => p.owner == Plugin.Id) ||
                    modelInfo == null || !modelInfo.Postfixes.Any(p => p.owner == Plugin.Id) ||
                    useImageInfo == null || !useImageInfo.Postfixes.Any(p => p.owner == Plugin.Id))
                    throw new InvalidOperationException("贴图或 Live2D 控制补丁未注册。");
                Log("[Hooks] UISprite.OnLoadSpriteEnd / L2DModel.Init / CfgExtension.IsUseImg 三个补丁已注册；强制禁用 Live2D=" + DisableLive2D);
            }
            catch
            {
                harmony.UnpatchSelf();
                throw;
            }
        }

        internal void Tick(Transform host)
        {
            if (disposed) return;
            if (!tickLogged)
            {
                Log("[Lifecycle] 独立宿主 Update 已进入；Keyboard=" + (Keyboard.current != null) +
                    "；EventSystem=" + (EventSystem.current != null));
                tickLogged = true;
            }
            if (panel == null && Time.unscaledTime >= nextUIAttempt && UIMgr.Canvas != null)
            {
                nextUIAttempt = Time.unscaledTime + 5f;
                try
                {
                    panel = new SkinPanel(host, catalog, ChoicesChanged, Log, () => hotkey.Value.ToString(), SetHotkey,
                        () => DisableLive2D, value => SaveSetting(disableLive2D, value, "强制禁用 Live2D"));
                    uiFailureLogged = false;
                    Log("[UI] 换肤面板已创建（无屏幕入口按钮）；快捷键=" + hotkey.Value);
                }
                catch (Exception ex)
                {
                    if (!uiFailureLogged) LogError("[UI] 面板创建失败：" + ex);
                    uiFailureLogged = true;
                }
            }
            Keyboard keyboard = Keyboard.current;
            // Binding consumes this frame, including the old shortcut and the newly assigned key.
            if (panel != null && panel.CaptureHotkey(keyboard)) return;
            if (keyboard == null || hotkey.Value == Key.None || !keyboard[hotkey.Value].wasPressedThisFrame) return;
            Log("[UI] 收到快捷键 " + hotkey.Value + "；面板就绪=" + (panel != null));
            if (panel != null) panel.Toggle();
        }

        internal void Log(string message) { logger.LogInfo(message); }
        internal void LogError(string message) { logger.LogError(message); }
        internal void LogPatchError(Exception ex) { logger.LogWarning("贴图替换失败，保留原资源：" + ex.Message); }

        private bool SetHotkey(Key key) { return SaveSetting(hotkey, key, "快捷键"); }

        private bool SaveSetting<T>(ConfigEntry<T> entry, T value, string name)
        {
            ConfigFile config = entry.ConfigFile;
            T previous = entry.Value;
            bool autoSave = config.SaveOnConfigSet;
            config.SaveOnConfigSet = false;
            try
            {
                entry.Value = value;
                config.Save();
                Log("[UI] " + name + "已保存：" + value);
                return true;
            }
            catch (Exception ex)
            {
                entry.Value = previous;
                logger.LogWarning("无法保存" + name + "，保留原设置：" + ex.Message);
                return false;
            }
            finally { config.SaveOnConfigSet = autoSave; }
        }

        private bool SaveChoices()
        {
            try { catalog.Save(statePath); return true; }
            catch (Exception ex) { logger.LogWarning("无法保存换肤选择：" + ex.Message); return false; }
        }

        private bool ChoicesChanged()
        {
            try { Textures.Refresh(); }
            catch (Exception ex) { logger.LogWarning("无法刷新换肤资源：" + ex.Message); return false; }
            return SaveChoices();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { if (harmony != null) harmony.UnpatchSelf(); }
            finally
            {
                try { if (panel != null) panel.Dispose(); }
                finally { if (Textures != null) Textures.Dispose(); }
                panel = null;
                Textures = null;
            }
            Log("[Lifecycle] 持久宿主关闭，已清理补丁和自有贴图。");
        }
    }

    internal static class ResourcePatches
    {
        [HarmonyPrefix]
        private static void SpritePrefix(UISprite __instance, ref Sprite __0)
        {
            ModRuntime state = Plugin.State;
            if (state == null || state.Textures == null) return;
            try { state.Textures.ObserveSprite(__instance, ref __0); }
            catch (Exception ex) { state.LogPatchError(ex); }
        }

        [HarmonyPostfix]
        private static void ModelPostfix(L2DModel __instance)
        {
            ModRuntime state = Plugin.State;
            if (state == null || state.Textures == null) return;
            try { state.Textures.ObserveModel(__instance); }
            catch (Exception ex) { state.LogPatchError(ex); }
        }
    }
}
