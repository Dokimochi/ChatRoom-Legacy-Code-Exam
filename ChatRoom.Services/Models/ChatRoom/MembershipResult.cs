namespace ChatRoom.Services.Models.ChatRoom
{
    /// <summary>
    /// The outcome of adding a user to, or removing a user from, a chat room.
    /// </summary>
    public enum MembershipResult
    {
        Success,
        RoomNotFound,
        UserNotFound,
        NotOwner,
        AlreadyMember,
        NotMember,
        CannotRemoveOwner,
    }
}
