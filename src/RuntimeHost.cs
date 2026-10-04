using System;
using UnityEngine;

namespace PengchengUniform
{
    public sealed class RuntimeHost : MonoBehaviour
    {
        private ModRuntime state;
        private bool shutdown;
        private bool updateErrorLogged;

        internal void Initialize(ModRuntime runtime)
        {
            state = runtime;
            state.Log("[Lifecycle] 独立持久宿主已创建；active=" + gameObject.activeInHierarchy + "；enabled=" + enabled);
        }

        private void Update()
        {
            if (shutdown || state == null) return;
            try
            {
                state.Tick(transform);
                updateErrorLogged = false;
            }
            catch (Exception ex)
            {
                if (!updateErrorLogged) state.LogError("[UI] 宿主更新失败：" + ex);
                updateErrorLogged = true;
            }
        }

        private void OnApplicationQuit() { Shutdown(); }
        private void OnDestroy() { Shutdown(); }

        private void Shutdown()
        {
            if (shutdown) return;
            shutdown = true;
            if (state == null) return;
            try { state.Dispose(); }
            finally
            {
                if (ReferenceEquals(Plugin.State, state)) Plugin.State = null;
                state = null;
            }
        }
    }
}
