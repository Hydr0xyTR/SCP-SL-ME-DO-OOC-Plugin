using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Core stateful coordinator for .me, .do, and .ooc roleplay messages.
    /// Manages independent message lifetimes via single next-expiry scheduling (no idle polling),
    /// strict spectator isolation, recipient filtering, and HUD re-rendering.
    /// </summary>
    public sealed class RoleplayChatService : IDisposable
    {
        private readonly IClock _clock;
        private readonly IScheduler _scheduler;
        private readonly IPlayerDirectory _playerDirectory;
        private readonly IHudSurface _hudSurface;
        private readonly object _syncRoot = new object();

        private readonly List<RoleplayMessage> _activeMessages = new List<RoleplayMessage>();
        private readonly Dictionary<string, DateTime> _lastCommandTimeByUser = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly HashSet<string> _playersWithActiveHud = new HashSet<string>(StringComparer.Ordinal);

        private HudStyleOptions _options;
        private long _nextSequenceId;
        private long _timerGeneration;
        private bool _disposed;

        public RoleplayChatService(
            HudStyleOptions options,
            IClock clock,
            IScheduler scheduler,
            IPlayerDirectory playerDirectory,
            IHudSurface hudSurface)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _playerDirectory = playerDirectory ?? throw new ArgumentNullException(nameof(playerDirectory));
            _hudSurface = hudSurface ?? throw new ArgumentNullException(nameof(hudSurface));
        }

        public int ActiveMessageCount
        {
            get
            {
                lock (_syncRoot)
                {
                    return _activeMessages.Count;
                }
            }
        }

        public bool HasTrackedHud(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return false;

            lock (_syncRoot)
            {
                return _playersWithActiveHud.Contains(userId);
            }
        }

        public bool HasCooldownEntry(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return false;

            lock (_syncRoot)
            {
                return _lastCommandTimeByUser.ContainsKey(userId);
            }
        }

        public void UpdateOptions(HudStyleOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                _options = options;
                DateTime now = _clock.UtcNow;
                PurgeExpiredMessages(now);
                TrimExcessMessages();

                if (!_options.IsEnabled)
                {
                    ClearAllInternal();
                    return;
                }

                RefreshAllHuds(now);
                RescheduleNextExpiry(now);
            }
        }

        public CommandExecutionResult SubmitCommand(PlayerSnapshot sender, RoleplayMessageType type, string rawArguments)
        {
            lock (_syncRoot)
            {
                if (_disposed || !_options.IsEnabled)
                    return CommandExecutionResult.Failed("Roleplay Chat eklentisi şu anda devre dışı.");

                if (!_options.IsCommandEnabled(type))
                    return CommandExecutionResult.Failed($".{HudStyleOptions.GetTagLabel(type).ToLowerInvariant()} komutu şu anda devre dışı.");

                // 1. Strict sender spectator check.
                if (!SpectatorPolicy.CanUseAndViewRoleplayChat(sender))
                {
                    if (sender != null && !string.IsNullOrEmpty(sender.UserId))
                    {
                        RemoveSpectatorHudInternal(sender.UserId, _clock.UtcNow, refreshOthers: false);
                    }

                    return CommandExecutionResult.Failed("İzleyici (Spectator) durumundayken rol yapma komutlarını kullanamazsınız.");
                }

                // 2. Empty / whitespace-only validation before cooldown or message creation.
                if (string.IsNullOrWhiteSpace(rawArguments))
                    return CommandExecutionResult.Failed(HudStyleOptions.GetUsageMessage(type));

                string sanitizedText = TextSanitizer.SanitizeMessage(rawArguments, _options.MaxMessageLength);
                if (string.IsNullOrWhiteSpace(sanitizedText))
                    return CommandExecutionResult.Failed(HudStyleOptions.GetUsageMessage(type));

                DateTime now = _clock.UtcNow;

                // 3. Optional anti-spam cooldown check (shared across .me, .do, and .ooc).
                if (_options.CommandCooldownSeconds > 0f &&
                    _lastCommandTimeByUser.TryGetValue(sender.UserId, out DateTime lastUsedUtc))
                {
                    double elapsed = (now - lastUsedUtc).TotalSeconds;
                    double remaining = _options.CommandCooldownSeconds - elapsed;
                    if (remaining > 0.01d)
                    {
                        int remainingSeconds = Math.Max(1, (int)Math.Ceiling(remaining));
                        return CommandExecutionResult.Failed($"Bir mesaj daha göndermek için {remainingSeconds} saniye beklemelisin.");
                    }
                }

                _lastCommandTimeByUser[sender.UserId] = now;

                PurgeExpiredMessages(now);

                // 4. Recipient distribution spectator check (and optional distance check).
                IReadOnlyList<PlayerSnapshot> allPlayers = _playerDirectory.GetAllPlayers();
                var eligibleRecipients = new List<string>();
                float range = _options.GetRange(type);
                float rangeSq = range > 0f ? range * range : 0f;

                for (int i = 0; i < allPlayers.Count; i++)
                {
                    PlayerSnapshot candidate = allPlayers[i];
                    if (!SpectatorPolicy.CanUseAndViewRoleplayChat(candidate))
                        continue;

                    if (rangeSq > 0f &&
                        !string.Equals(candidate.UserId, sender.UserId, StringComparison.Ordinal) &&
                        candidate.DistanceSquaredTo(sender.PositionX, sender.PositionY, sender.PositionZ) > rangeSq)
                    {
                        continue;
                    }

                    eligibleRecipients.Add(candidate.UserId);
                }

                string safeSenderName = TextSanitizer.SanitizePlayerName(sender.DisplayName);
                float duration = Math.Max(0.5f, _options.MessageDurationSeconds);

                var message = new RoleplayMessage(
                    ++_nextSequenceId,
                    sender.UserId,
                    safeSenderName,
                    type,
                    sanitizedText,
                    now,
                    now.AddSeconds(duration),
                    eligibleRecipients);

                if (_options.IsMessageVisible(type))
                {
                    _activeMessages.Add(message);
                    TrimExcessMessages();
                    RefreshAllHuds(now);
                    RescheduleNextExpiry(now);
                }

                return CommandExecutionResult.Succeeded("Mesaj HUD üzerinden gönderildi.", message);
            }
        }

        public void HandlePlayerBecameSpectator(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                DateTime now = _clock.UtcNow;
                bool removedAuthored = RemoveSpectatorHudInternal(userId, now, refreshOthers: _options.ClearPlayerMessagesOnSpectator);

                if (removedAuthored)
                {
                    RefreshAllHuds(now);
                    RescheduleNextExpiry(now);
                }
            }
        }

        public void HandlePlayerBecameActive(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                PlayerSnapshot snapshot = _playerDirectory.GetPlayer(userId);
                if (!SpectatorPolicy.CanUseAndViewRoleplayChat(snapshot))
                {
                    RemoveSpectatorHudInternal(userId, _clock.UtcNow, refreshOthers: false);
                }
            }
        }

        public void HandlePlayerLeft(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                _lastCommandTimeByUser.Remove(userId);
                _playersWithActiveHud.Remove(userId);

                for (int i = 0; i < _activeMessages.Count; i++)
                {
                    _activeMessages[i].EligibleRecipientUserIds.Remove(userId);
                }

                _hudSurface.OnPlayerDisconnected(userId);
            }
        }

        public void ResetRound()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                ClearAllInternal();
            }
        }

        public void ProcessExpirations()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                DateTime now = _clock.UtcNow;
                PurgeExpiredMessages(now);
                RefreshAllHuds(now);
                RescheduleNextExpiry(now);
            }
        }

        public IReadOnlyList<RoleplayMessage> GetVisibleMessagesForPlayer(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return Array.Empty<RoleplayMessage>();

            lock (_syncRoot)
            {
                if (_disposed || !_options.IsEnabled)
                    return Array.Empty<RoleplayMessage>();

                PlayerSnapshot player = _playerDirectory.GetPlayer(userId);
                if (!SpectatorPolicy.CanUseAndViewRoleplayChat(player))
                    return Array.Empty<RoleplayMessage>();

                DateTime now = _clock.UtcNow;
                return CollectVisibleMessagesForPlayer(userId, now);
            }
        }

        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                ClearAllInternal();
                _disposed = true;
            }
        }

        private bool RemoveSpectatorHudInternal(string userId, DateTime now, bool refreshOthers)
        {
            _playersWithActiveHud.Remove(userId);

            for (int i = 0; i < _activeMessages.Count; i++)
            {
                _activeMessages[i].EligibleRecipientUserIds.Remove(userId);
            }

            // Always ensure the newly-spectating player's HUD is cleared immediately.
            _hudSurface.ClearHud(userId);

            if (!refreshOthers)
                return false;

            int removedCount = _activeMessages.RemoveAll(m => string.Equals(m.SenderUserId, userId, StringComparison.Ordinal));
            if (removedCount > 0)
            {
                PurgeExpiredMessages(now);
                return true;
            }

            return false;
        }

        private void ClearAllInternal()
        {
            _timerGeneration++;
            _scheduler.CancelAll();
            _activeMessages.Clear();
            _lastCommandTimeByUser.Clear();
            _playersWithActiveHud.Clear();
            _hudSurface.ClearAll();
        }

        private void PurgeExpiredMessages(DateTime now)
        {
            for (int i = _activeMessages.Count - 1; i >= 0; i--)
            {
                if (_activeMessages[i].ExpiresAtUtc <= now)
                {
                    _activeMessages.RemoveAt(i);
                }
            }
        }

        private void TrimExcessMessages()
        {
            int maxMessages = Math.Max(1, _options.MaxMessages);
            if (_activeMessages.Count <= maxMessages)
                return;

            int removeCount = _activeMessages.Count - maxMessages;
            _activeMessages.RemoveRange(0, removeCount);
        }

        private List<RoleplayMessage> CollectVisibleMessagesForPlayer(string userId, DateTime now)
        {
            int maxMessages = Math.Max(1, _options.MaxMessages);
            var visible = new List<RoleplayMessage>(Math.Min(maxMessages, _activeMessages.Count));

            for (int i = 0; i < _activeMessages.Count; i++)
            {
                RoleplayMessage message = _activeMessages[i];
                if (message.ExpiresAtUtc <= now)
                    continue;

                if (!_options.IsMessageVisible(message.Type))
                    continue;

                if (!message.EligibleRecipientUserIds.Contains(userId))
                    continue;

                visible.Add(message);
            }

            if (visible.Count > maxMessages)
            {
                visible.RemoveRange(0, visible.Count - maxMessages);
            }

            // Guarantee oldest-first (top) to newest-last (bottom).
            visible.Sort((a, b) =>
            {
                int cmp = a.CreatedAtUtc.CompareTo(b.CreatedAtUtc);
                return cmp != 0 ? cmp : a.SequenceId.CompareTo(b.SequenceId);
            });

            return visible;
        }

        private void RefreshAllHuds(DateTime now)
        {
            IReadOnlyList<PlayerSnapshot> players = _playerDirectory.GetAllPlayers();
            var onlineUserIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < players.Count; i++)
            {
                PlayerSnapshot player = players[i];
                if (player == null || string.IsNullOrEmpty(player.UserId))
                    continue;

                onlineUserIds.Add(player.UserId);

                // Defense-in-depth spectator verification right at HUD rendering time.
                if (!SpectatorPolicy.CanUseAndViewRoleplayChat(player))
                {
                    if (_playersWithActiveHud.Remove(player.UserId))
                    {
                        _hudSurface.ClearHud(player.UserId);
                    }
                    continue;
                }

                List<RoleplayMessage> visible = CollectVisibleMessagesForPlayer(player.UserId, now);
                if (visible.Count == 0)
                {
                    if (_playersWithActiveHud.Remove(player.UserId))
                    {
                        _hudSurface.ClearHud(player.UserId);
                    }
                    continue;
                }

                float maxRemaining = 0f;
                for (int m = 0; m < visible.Count; m++)
                {
                    float remaining = (float)(visible[m].ExpiresAtUtc - now).TotalSeconds;
                    if (remaining > maxRemaining)
                        maxRemaining = remaining;
                }

                _playersWithActiveHud.Add(player.UserId);
                _hudSurface.RenderHud(player.UserId, visible, _options, Math.Max(0.1f, maxRemaining));
            }

            // Prune any disconnected players that may have slipped past Left/Destroying.
            if (_playersWithActiveHud.Count > 0)
            {
                List<string> staleUsers = _playersWithActiveHud.Where(id => !onlineUserIds.Contains(id)).ToList();
                for (int i = 0; i < staleUsers.Count; i++)
                {
                    _playersWithActiveHud.Remove(staleUsers[i]);
                }
            }
        }

        private void RescheduleNextExpiry(DateTime now)
        {
            _timerGeneration++;
            _scheduler.CancelAll();

            if (_activeMessages.Count == 0)
                return;

            DateTime earliestExpiry = _activeMessages[0].ExpiresAtUtc;
            for (int i = 1; i < _activeMessages.Count; i++)
            {
                if (_activeMessages[i].ExpiresAtUtc < earliestExpiry)
                    earliestExpiry = _activeMessages[i].ExpiresAtUtc;
            }

            float delay = Math.Max(0.05f, (float)(earliestExpiry - now).TotalSeconds);
            long scheduledGen = _timerGeneration;

            _scheduler.ScheduleOnce(delay, () =>
            {
                lock (_syncRoot)
                {
                    if (_disposed || scheduledGen != _timerGeneration)
                        return;

                    DateTime tickNow = _clock.UtcNow;
                    PurgeExpiredMessages(tickNow);
                    RefreshAllHuds(tickNow);
                    RescheduleNextExpiry(tickNow);
                }
            });
        }
    }
}
