using CommandSystem;
using RoleplayChat.Core;

namespace RoleplayChat.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OocCommand : RoleplayCommandBase
    {
        public OocCommand()
        {
        }

        internal OocCommand(RoleplayChatService service) : base(service)
        {
        }

        public override string Command => "ooc";
        public override string Description => "Displays an out-of-character message on the roleplay HUD (.ooc <message>).";
        protected override RoleplayMessageType MessageType => RoleplayMessageType.Ooc;
    }
}
