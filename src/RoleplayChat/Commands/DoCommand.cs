using CommandSystem;
using RoleplayChat.Core;

namespace RoleplayChat.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DoCommand : RoleplayCommandBase
    {
        public DoCommand()
        {
        }

        internal DoCommand(RoleplayChatService service) : base(service)
        {
        }

        public override string Command => "do";
        public override string Description => "Displays an in-character environment/state description on the roleplay HUD (.do <message>).";
        protected override RoleplayMessageType MessageType => RoleplayMessageType.Do;
    }
}
