using System;
using System.Runtime.CompilerServices;
using Exiled.API.Enums;
using Exiled.API.Features;
using RoleplayChat.Core;
using RoleplayChat.Events;
using RoleplayChat.Hud;

[assembly: InternalsVisibleTo("RoleplayChat.Tests")]

namespace RoleplayChat
{
    /// <summary>
    /// EXILED plugin entry point for SCP:SL Roleplay Chat (.me, .do, .ooc).
    /// </summary>
    public sealed class Plugin : Plugin<Config>
    {
        public override string Name => "RoleplayChat";
        public override string Author => "Hydr0xy";
        public override string Prefix => "roleplay_chat";
        public override Version Version => new Version(1, 0, 0);
        public override Version RequiredExiledVersion => new Version(9, 15, 2);
        public override PluginPriority Priority => PluginPriority.Low;

        public static Plugin Instance { get; private set; }
        public RoleplayChatService Service { get; private set; }

        private LazyHudSurface _hudSurface;
        private PlayerEventHandler _eventHandler;

        public override void OnEnabled()
        {
            Instance = this;

            _hudSurface = new LazyHudSurface(() => Config.HudBackend);
            Service = new RoleplayChatService(
                Config.ToHudStyleOptions(),
                new SystemClock(),
                new MecScheduler(),
                new ExiledPlayerDirectory(),
                _hudSurface);

            _eventHandler = new PlayerEventHandler(Service, _hudSurface, () => Config);
            _eventHandler.Subscribe();

            base.OnEnabled();
            Log.Info($"[RoleplayChat] v{Version} enabled (EXILED {RequiredExiledVersion}+).");
        }

        public override void OnDisabled()
        {
            if (_eventHandler != null)
            {
                _eventHandler.Unsubscribe();
                _eventHandler = null;
            }

            if (Service != null)
            {
                Service.Dispose();
                Service = null;
            }

            _hudSurface = null;
            Instance = null;

            base.OnDisabled();
            Log.Info("[RoleplayChat] Disabled cleanly.");
        }
    }
}
