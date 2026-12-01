namespace ChatRoom.Services.Models.ChatRoom
{
    public class ChatRoomModel
    {
        public int Id { get; init; }

        public string Name { get; init; }

        /// <summary>
        /// The user name of the room owner.
        /// </summary>
        public string Owner { get; init; }

        /// <summary>
        /// The identifier of the room owner, used for authorization checks.
        /// </summary>
        public string OwnerId { get; init; }
    }
}
