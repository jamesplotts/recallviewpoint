using Railroader.Modding;
using UnityEngine;

namespace RecallViewpoint
{
    // Entry point for Railroader's built-in mod loader (0.6+). This class must not
    // touch Harmony types: they only resolve after HarmonyResolver is installed.
    public sealed class ModEntry : IModEntryPoint
    {
        internal static IModLogger Log;
        private GameObject _host;

        public void OnModLoad(IModContext context)
        {
            Log = context.Log;
            HarmonyResolver.Install(context.ModDirectory);
            Patcher.Patch(context.ModIdentifier);
            _host = new GameObject("RecallViewpoint");
            Object.DontDestroyOnLoad(_host);
            _host.AddComponent<RecallKey>();
        }

        public void OnModUnload()
        {
            Patcher.Unpatch();
            if (_host != null)
                Object.Destroy(_host);
            _host = null;
            Log = null;
        }
    }
}
