using Config;
using HarmonyLib;

namespace PengchengUniform
{
    internal static class Live2DPatches
    {
        // Match workshop 3673208723: select the game's static portrait branch,
        // rather than hiding a model and leaving the character invisible.
        [HarmonyPostfix]
        internal static void UseImagePostfix(PersonCfg __0, ref bool __result)
        {
            ModRuntime state = Plugin.State;
            if (__0 != null && state != null && state.DisableLive2D) __result = true;
        }
    }
}
