using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Exiled.API.Features;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    /// <summary>
    /// Reflection-based HintServiceMeow HUD backend. Maintains a single centralized multi-line
    /// <c>Hint</c> (<c>RoleplayChat.Hud</c>) per player inside the explicit <c>RoleplayChat</c>
    /// HintCollection group so all command types (.me, .do, .ooc) share one vertical layout,
    /// rebuild atomically on every message add/expiry, never rely on <see cref="Assembly.GetCallingAssembly"/>,
    /// and never collide at the same screen coordinate.
    /// </summary>
    internal sealed class HintServiceMeowHudBackend : IHudSurface
    {
        internal const string HintGroupName = "RoleplayChat";
        internal const string CentralHintId = "RoleplayChat.Hud";

        private sealed class PlayerHintState
        {
            public object Display;
            public object Hint;
            public float LastHudX;
            public float LastHudY;
            public int LastFontSize;
            public float LastLineHeight;
            public string LastText;
        }

        private readonly MethodInfo _getPlayerDisplayMethod;
        private readonly MethodInfo _addHintWithGroupMethod;
        private readonly MethodInfo _removeHintWithGroupMethod;
        private readonly MethodInfo _forceUpdateMethod;

        private readonly Type _hintType;
        private readonly PropertyInfo _idProp;
        private readonly PropertyInfo _alignmentProp;
        private readonly PropertyInfo _yAlignProp;
        private readonly PropertyInfo _xCoordProp;
        private readonly PropertyInfo _yCoordProp;
        private readonly PropertyInfo _fontSizeProp;
        private readonly PropertyInfo _lineHeightProp;
        private readonly PropertyInfo _syncSpeedProp;
        private readonly PropertyInfo _hideProp;
        private readonly PropertyInfo _textProp;

        private readonly object _leftAlignment;
        private readonly object _bottomVerticalAlign;
        private readonly object _syncSpeed;

        private readonly Dictionary<string, PlayerHintState> _stateByUser = new Dictionary<string, PlayerHintState>(StringComparer.Ordinal);

        private HintServiceMeowHudBackend(
            MethodInfo getPlayerDisplayMethod,
            MethodInfo addHintWithGroupMethod,
            MethodInfo removeHintWithGroupMethod,
            MethodInfo forceUpdateMethod,
            Type hintType,
            PropertyInfo idProp,
            PropertyInfo alignmentProp,
            PropertyInfo yAlignProp,
            PropertyInfo xCoordProp,
            PropertyInfo yCoordProp,
            PropertyInfo fontSizeProp,
            PropertyInfo lineHeightProp,
            PropertyInfo syncSpeedProp,
            PropertyInfo hideProp,
            PropertyInfo textProp,
            object leftAlignment,
            object bottomVerticalAlign,
            object syncSpeed)
        {
            _getPlayerDisplayMethod = getPlayerDisplayMethod;
            _addHintWithGroupMethod = addHintWithGroupMethod;
            _removeHintWithGroupMethod = removeHintWithGroupMethod;
            _forceUpdateMethod = forceUpdateMethod;
            _hintType = hintType;
            _idProp = idProp;
            _alignmentProp = alignmentProp;
            _yAlignProp = yAlignProp;
            _xCoordProp = xCoordProp;
            _yCoordProp = yCoordProp;
            _fontSizeProp = fontSizeProp;
            _lineHeightProp = lineHeightProp;
            _syncSpeedProp = syncSpeedProp;
            _hideProp = hideProp;
            _textProp = textProp;
            _leftAlignment = leftAlignment;
            _bottomVerticalAlign = bottomVerticalAlign;
            _syncSpeed = syncSpeed;
        }

        public static bool TryCreate(Assembly hsmAssembly, out HintServiceMeowHudBackend backend)
        {
            backend = null;
            if (hsmAssembly == null)
                return false;

            try
            {
                Type playerDisplayType = hsmAssembly.GetType("HintServiceMeow.Core.Utilities.PlayerDisplay");
                Type abstractHintType = hsmAssembly.GetType("HintServiceMeow.Core.Models.Hints.AbstractHint");
                Type hintType = hsmAssembly.GetType("HintServiceMeow.Core.Models.Hints.Hint");
                Type alignmentType = hsmAssembly.GetType("HintServiceMeow.Core.Enum.HintAlignment");
                Type verticalAlignType = hsmAssembly.GetType("HintServiceMeow.Core.Enum.HintVerticalAlign");
                Type syncSpeedType = hsmAssembly.GetType("HintServiceMeow.Core.Enum.HintSyncSpeed");

                if (playerDisplayType == null || abstractHintType == null || hintType == null ||
                    alignmentType == null || verticalAlignType == null || syncSpeedType == null)
                {
                    return false;
                }

                MethodInfo getMethod = playerDisplayType
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m =>
                    {
                        if (m.Name != "Get")
                            return false;
                        ParameterInfo[] parameters = m.GetParameters();
                        return parameters.Length == 1 &&
                               string.Equals(parameters[0].ParameterType.FullName, "ReferenceHub", StringComparison.Ordinal);
                    });

                MethodInfo addHintWithGroupMethod = playerDisplayType.GetMethod(
                    "AddHint",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { abstractHintType, typeof(string) },
                    null);

                MethodInfo removeHintWithGroupMethod = playerDisplayType.GetMethod(
                    "RemoveHint",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { abstractHintType, typeof(string) },
                    null);

                MethodInfo forceUpdateMethod = playerDisplayType.GetMethod(
                    "ForceUpdate",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { typeof(bool) },
                    null);

                if (getMethod == null || addHintWithGroupMethod == null || removeHintWithGroupMethod == null)
                    return false;

                PropertyInfo idProp = hintType.GetProperty("Id");
                PropertyInfo alignmentProp = hintType.GetProperty("Alignment");
                PropertyInfo yAlignProp = hintType.GetProperty("YCoordinateAlign");
                PropertyInfo xCoordProp = hintType.GetProperty("XCoordinate");
                PropertyInfo yCoordProp = hintType.GetProperty("YCoordinate");
                PropertyInfo fontSizeProp = hintType.GetProperty("FontSize");
                PropertyInfo lineHeightProp = hintType.GetProperty("LineHeight");
                PropertyInfo syncSpeedProp = hintType.GetProperty("SyncSpeed");
                PropertyInfo hideProp = hintType.GetProperty("Hide");
                PropertyInfo textProp = hintType.GetProperty("Text");

                if (idProp == null || alignmentProp == null || yAlignProp == null ||
                    xCoordProp == null || yCoordProp == null || fontSizeProp == null ||
                    lineHeightProp == null || syncSpeedProp == null || hideProp == null || textProp == null)
                {
                    return false;
                }

                object leftAlignment = Enum.Parse(alignmentType, "Left");
                object bottomVerticalAlign = Enum.Parse(verticalAlignType, "Bottom");
                object syncSpeed = Enum.IsDefined(syncSpeedType, "Fastest")
                    ? Enum.Parse(syncSpeedType, "Fastest")
                    : Enum.Parse(syncSpeedType, "Fast");

                backend = new HintServiceMeowHudBackend(
                    getMethod,
                    addHintWithGroupMethod,
                    removeHintWithGroupMethod,
                    forceUpdateMethod,
                    hintType,
                    idProp,
                    alignmentProp,
                    yAlignProp,
                    xCoordProp,
                    yCoordProp,
                    fontSizeProp,
                    lineHeightProp,
                    syncSpeedProp,
                    hideProp,
                    textProp,
                    leftAlignment,
                    bottomVerticalAlign,
                    syncSpeed);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void RenderHud(string userId, IReadOnlyList<RoleplayMessage> orderedMessages, HudStyleOptions style, float remainingSeconds)
        {
            Player player = ExiledPlayerDirectory.FindOnlinePlayer(userId);
            if (player == null || !player.IsConnected || player.ReferenceHub == null)
                return;

            string centralContent = HudFormatter.BuildCentralHudContent(orderedMessages, style);
            if (string.IsNullOrEmpty(centralContent))
            {
                ClearHud(userId);
                return;
            }

            try
            {
                object display = _getPlayerDisplayMethod.Invoke(null, new object[] { player.ReferenceHub });
                if (display == null)
                    return;

                int fontSize = style != null ? Math.Max(8, style.FontSize) : 22;
                float hudX = style != null ? style.HudX : 0f;
                float hudY = style != null ? style.HudY : 860f;
                float lineHeight = HudFormatter.ComputeHintServiceMeowLineHeight(style);

                RenderToDisplay(userId, display, centralContent, hudX, hudY, fontSize, lineHeight);
            }
            catch (Exception ex)
            {
                Log.Debug($"[RoleplayChat] HintServiceMeow render error for {userId}: {ex.Message}");
            }
        }

        internal void RenderToDisplay(
            string userId,
            object display,
            string centralContent,
            float hudX,
            float hudY,
            int fontSize,
            float lineHeight)
        {
            if (string.IsNullOrEmpty(userId) || display == null)
                return;

            if (string.IsNullOrEmpty(centralContent))
            {
                ClearDisplayHint(userId, display);
                return;
            }

            if (!_stateByUser.TryGetValue(userId, out PlayerHintState state) || !ReferenceEquals(state.Display, display))
            {
                if (state != null && state.Display != null && state.Hint != null)
                {
                    SafeRemoveHint(state.Display, state.Hint);
                }

                object hint = Activator.CreateInstance(_hintType);
                _idProp.SetValue(hint, CentralHintId);
                _alignmentProp.SetValue(hint, _leftAlignment);
                _yAlignProp.SetValue(hint, _bottomVerticalAlign);
                _xCoordProp.SetValue(hint, hudX);
                _yCoordProp.SetValue(hint, hudY);
                _fontSizeProp.SetValue(hint, fontSize);
                _lineHeightProp.SetValue(hint, lineHeight);
                _syncSpeedProp.SetValue(hint, _syncSpeed);
                _hideProp.SetValue(hint, false);
                _textProp.SetValue(hint, centralContent);

                state = new PlayerHintState
                {
                    Display = display,
                    Hint = hint,
                    LastHudX = hudX,
                    LastHudY = hudY,
                    LastFontSize = fontSize,
                    LastLineHeight = lineHeight,
                    LastText = centralContent
                };

                _stateByUser[userId] = state;
                _addHintWithGroupMethod.Invoke(display, new[] { hint, HintGroupName });
                _forceUpdateMethod?.Invoke(display, new object[] { true });
                return;
            }

            // Only touch properties whose values actually changed so UpdateAnalyzer never gets flooded.
            if (!NearlyEqual(state.LastHudX, hudX))
            {
                _xCoordProp.SetValue(state.Hint, hudX);
                state.LastHudX = hudX;
            }

            if (!NearlyEqual(state.LastHudY, hudY))
            {
                _yCoordProp.SetValue(state.Hint, hudY);
                state.LastHudY = hudY;
            }

            if (state.LastFontSize != fontSize)
            {
                _fontSizeProp.SetValue(state.Hint, fontSize);
                state.LastFontSize = fontSize;
            }

            if (!NearlyEqual(state.LastLineHeight, lineHeight))
            {
                _lineHeightProp.SetValue(state.Hint, lineHeight);
                state.LastLineHeight = lineHeight;
            }

            if (!string.Equals(state.LastText, centralContent, StringComparison.Ordinal))
            {
                _textProp.SetValue(state.Hint, centralContent);
                state.LastText = centralContent;
            }

            _forceUpdateMethod?.Invoke(display, new object[] { true });
        }

        public void ClearHud(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            Player player = ExiledPlayerDirectory.FindOnlinePlayer(userId);
            if (player != null && player.IsConnected && player.ReferenceHub != null)
            {
                RemoveTrackedHint(userId, player.ReferenceHub);
            }
            else
            {
                _stateByUser.Remove(userId);
            }
        }

        public void ClearAll()
        {
            foreach (Player player in Player.List)
            {
                if (player == null || !player.IsConnected || player.ReferenceHub == null)
                    continue;

                string userId = ExiledPlayerDirectory.GetCanonicalUserId(player);
                RemoveTrackedHint(userId, player.ReferenceHub);
            }

            _stateByUser.Clear();
        }

        public void OnPlayerDisconnected(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            _stateByUser.Remove(userId);
        }

        private void ClearDisplayHint(string userId, object display)
        {
            if (_stateByUser.TryGetValue(userId, out PlayerHintState state) && state.Hint != null)
            {
                SafeRemoveHint(display, state.Hint);
                _forceUpdateMethod?.Invoke(display, new object[] { true });
            }

            _stateByUser.Remove(userId);
        }

        private void RemoveTrackedHint(string userId, ReferenceHub hub)
        {
            try
            {
                if (_stateByUser.TryGetValue(userId, out PlayerHintState state) && state.Hint != null)
                {
                    object display = _getPlayerDisplayMethod.Invoke(null, new object[] { hub });
                    if (display != null)
                    {
                        SafeRemoveHint(display, state.Hint);
                        _forceUpdateMethod?.Invoke(display, new object[] { true });
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Debug($"[RoleplayChat] HintServiceMeow clear error: {ex.Message}");
            }
            finally
            {
                _stateByUser.Remove(userId);
            }
        }

        private void SafeRemoveHint(object display, object hint)
        {
            try
            {
                _removeHintWithGroupMethod.Invoke(display, new[] { hint, HintGroupName });
            }
            catch
            {
                // Ignore if display or hint was already destroyed/cleared.
            }
        }

        private static bool NearlyEqual(float a, float b)
        {
            return Math.Abs(a - b) <= 0.001f;
        }
    }
}
