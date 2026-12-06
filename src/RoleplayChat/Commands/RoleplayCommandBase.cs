using System;
using CommandSystem;
using Exiled.API.Features;
using RoleplayChat.Core;
using RoleplayChat.Hud;

namespace RoleplayChat.Commands
{
    /// <summary>
    /// Base command handler for .me, .do, and .ooc roleplay client commands.
    /// </summary>
    public abstract class RoleplayCommandBase : ICommand
    {
        private readonly RoleplayChatService _injectedService;

        protected RoleplayCommandBase()
        {
        }

        internal RoleplayCommandBase(RoleplayChatService service)
        {
            _injectedService = service;
        }

        public abstract string Command { get; }
        public virtual string[] Aliases => Array.Empty<string>();
        public abstract string Description { get; }
        protected abstract RoleplayMessageType MessageType { get; }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            RoleplayChatService service = _injectedService ?? Plugin.Instance?.Service;
            if (service == null)
            {
                response = "Roleplay Chat eklentisi şu anda devre dışı.";
                return false;
            }

            Player player = sender != null ? Player.Get(sender) : null;
            if (player == null)
            {
                response = "Bu komut yalnızca sunucudaki aktif bir oyuncu tarafından kullanılabilir.";
                return false;
            }

            PlayerSnapshot snapshot = ExiledPlayerDirectory.ToSnapshot(player);
            return ExecuteWithSnapshot(snapshot, arguments, service, out response);
        }

        internal bool ExecuteWithSnapshot(
            PlayerSnapshot senderSnapshot,
            ArraySegment<string> arguments,
            RoleplayChatService service,
            out string response)
        {
            if (service == null)
            {
                response = "Roleplay Chat eklentisi şu anda devre dışı.";
                return false;
            }

            string rawArguments = arguments.Count > 0
                ? string.Join(" ", arguments)
                : string.Empty;

            CommandExecutionResult result = service.SubmitCommand(senderSnapshot, MessageType, rawArguments);
            response = result.FeedbackMessage;
            return result.Success;
        }
    }
}
