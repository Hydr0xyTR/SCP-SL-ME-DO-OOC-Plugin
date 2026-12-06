namespace RoleplayChat.Core
{
    /// <summary>
    /// Supported roleplay chat command categories.
    /// </summary>
    public enum RoleplayMessageType
    {
        /// <summary>
        /// In-character action description (.me).
        /// </summary>
        Me,

        /// <summary>
        /// In-character environment or outcome description (.do).
        /// </summary>
        Do,

        /// <summary>
        /// Out-of-character communication (.ooc).
        /// </summary>
        Ooc
    }
}
