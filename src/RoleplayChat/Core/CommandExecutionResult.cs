namespace RoleplayChat.Core
{
    /// <summary>
    /// Result returned after processing a roleplay chat command.
    /// </summary>
    public sealed class CommandExecutionResult
    {
        private CommandExecutionResult(bool success, string feedbackMessage, RoleplayMessage createdMessage)
        {
            Success = success;
            FeedbackMessage = feedbackMessage ?? string.Empty;
            CreatedMessage = createdMessage;
        }

        public bool Success { get; }
        public string FeedbackMessage { get; }
        public RoleplayMessage CreatedMessage { get; }

        public static CommandExecutionResult Succeeded(string feedbackMessage, RoleplayMessage message)
        {
            return new CommandExecutionResult(true, feedbackMessage, message);
        }

        public static CommandExecutionResult Failed(string feedbackMessage)
        {
            return new CommandExecutionResult(false, feedbackMessage, null);
        }
    }
}
