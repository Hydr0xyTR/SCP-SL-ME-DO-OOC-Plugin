using CommandSystem;
using RoleplayChat.Core;

namespace RoleplayChat.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class MeCommand : RoleplayCommandBase
    {
        public MeCommand()
        {
        }

        internal MeCommand(RoleplayChatService service) : base(service)
        {
        }

        public override string Command => "me";
        public override string Description => "Displays an in-character action on the roleplay HUD (.me <message>).";
        protected override RoleplayMessageType MessageType => RoleplayMessageType.Me;
    }
}
