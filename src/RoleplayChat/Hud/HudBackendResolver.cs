using System;
using System.Linq;
using System.Reflection;
using Exiled.API.Features;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    public enum HudBackendMode
    {
        Auto,
        HintServiceMeow,
        NativeHint
    }

    /// <summary>
    /// Selects the active HUD backend safely across HintServiceMeow, HintServiceMeow-Exiled,
    /// and built-in NativeHint fallback.
    /// </summary>
    internal static class HudBackendResolver
    {
        public static Assembly FindHintServiceMeowAssembly()
        {
            return AppDomain.CurrentDomain
                .GetAssemblies()
                .FirstOrDefault(a =>
                {
                    string name = a.GetName().Name;
                    return string.Equals(name, "HintServiceMeow", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(name, "HintServiceMeow-Exiled", StringComparison.OrdinalIgnoreCase);
                });
        }

        public static bool IsHintServiceMeowLoaded()
        {
            return FindHintServiceMeowAssembly() != null;
        }

        public static IHudSurface Resolve(HudBackendMode mode)
        {
            if (mode == HudBackendMode.NativeHint)
            {
                Log.Info("[RoleplayChat] Using NativeHint HUD backend (configured).");
                return new NativeHintHudBackend();
            }

            Assembly hsmAssembly = FindHintServiceMeowAssembly();
            if (hsmAssembly != null && HintServiceMeowHudBackend.TryCreate(hsmAssembly, out HintServiceMeowHudBackend hsmBackend))
            {
                Log.Info($"[RoleplayChat] {hsmAssembly.GetName().Name} detected; using HintServiceMeow HUD backend.");
                return hsmBackend;
            }

            if (mode == HudBackendMode.HintServiceMeow)
            {
                Log.Warn("[RoleplayChat] HudBackend was set to HintServiceMeow, but HintServiceMeow could not be resolved. Falling back to NativeHint.");
            }
            else
            {
                Log.Info("[RoleplayChat] HintServiceMeow not detected; using NativeHint fallback HUD backend.");
            }

            return new NativeHintHudBackend();
        }
    }
}
