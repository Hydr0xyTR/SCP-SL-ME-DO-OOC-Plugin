using System;
using Exiled.Events.EventArgs.Player;
using PlayerRoles;
using RoleplayChat.Core;
using RoleplayChat.Hud;
using PlayerHandlers = Exiled.Events.Handlers.Player;
using ServerHandlers = Exiled.Events.Handlers.Server;

namespace RoleplayChat.Events
{
    /// <summary>
    /// Subscribes to EXILED player and server lifecycle events to enforce spectator HUD isolation,
    /// clean up disconnected player state, and reset round buffers without polling.
    /// </summary>
    internal sealed class PlayerEventHandler
    {
        private readonly RoleplayChatService _service;
        private readonly LazyHudSurface _hudSurface;
        private readonly Func<Config> _configProvider;
        private HudBackendMode _lastBackendMode;
        private bool _subscribed;

        public PlayerEventHandler(RoleplayChatService service, LazyHudSurface hudSurface, Func<Config> configProvider)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _hudSurface = hudSurface ?? throw new ArgumentNullException(nameof(hudSurface));
            _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
            _lastBackendMode = _configProvider().HudBackend;
        }

        public void Subscribe()
        {
            if (_subscribed)
                return;

            PlayerHandlers.ChangingRole += OnChangingRole;
            PlayerHandlers.Died += OnDied;
            PlayerHandlers.Spawned += OnSpawned;
            PlayerHandlers.Left += OnLeft;
            PlayerHandlers.Destroying += OnDestroying;

            ServerHandlers.WaitingForPlayers += OnRoundReset;
            ServerHandlers.RestartingRound += OnRoundReset;
            ServerHandlers.ReloadedConfigs += OnReloadedConfigs;

            _subscribed = true;
        }

        public void Unsubscribe()
        {
            if (!_subscribed)
                return;

            PlayerHandlers.ChangingRole -= OnChangingRole;
            PlayerHandlers.Died -= OnDied;
            PlayerHandlers.Spawned -= OnSpawned;
            PlayerHandlers.Left -= OnLeft;
            PlayerHandlers.Destroying -= OnDestroying;

            ServerHandlers.WaitingForPlayers -= OnRoundReset;
            ServerHandlers.RestartingRound -= OnRoundReset;
            ServerHandlers.ReloadedConfigs -= OnReloadedConfigs;

            _subscribed = false;
        }

        private void OnChangingRole(ChangingRoleEventArgs ev)
        {
            if (!ev.IsAllowed || ev.Player == null)
                return;

            if (SpectatorPolicy.IsSpectatorOrIneligibleRole(ev.NewRole))
            {
                _service.HandlePlayerBecameSpectator(ExiledPlayerDirectory.GetCanonicalUserId(ev.Player));
            }
        }

        private void OnDied(DiedEventArgs ev)
        {
            if (ev.Player == null)
                return;

            _service.HandlePlayerBecameSpectator(ExiledPlayerDirectory.GetCanonicalUserId(ev.Player));
        }

        private void OnSpawned(SpawnedEventArgs ev)
        {
            if (ev.Player == null)
                return;

            string userId = ExiledPlayerDirectory.GetCanonicalUserId(ev.Player);
            RoleTypeId roleType = ev.Player.Role != null ? ev.Player.Role.Type : RoleTypeId.None;

            if (SpectatorPolicy.IsSpectatorOrIneligibleRole(roleType) ||
                ev.Player.IsDead ||
                !ev.Player.IsAlive ||
                ev.Player.IsOverwatchEnabled)
            {
                _service.HandlePlayerBecameSpectator(userId);
            }
            else
            {
                _service.HandlePlayerBecameActive(userId);
            }
        }

        private void OnLeft(LeftEventArgs ev)
        {
            if (ev.Player == null)
                return;

            _service.HandlePlayerLeft(ExiledPlayerDirectory.GetCanonicalUserId(ev.Player));
        }

        private void OnDestroying(DestroyingEventArgs ev)
        {
            if (ev.Player == null)
                return;

            _service.HandlePlayerLeft(ExiledPlayerDirectory.GetCanonicalUserId(ev.Player));
        }

        private void OnRoundReset()
        {
            _service.ResetRound();
        }

        private void OnReloadedConfigs()
        {
            Config cfg = _configProvider();
            if (cfg.HudBackend != _lastBackendMode)
            {
                _lastBackendMode = cfg.HudBackend;
                _hudSurface.ResetBackend();
            }

            _service.UpdateOptions(cfg.ToHudStyleOptions());
        }
    }
}
