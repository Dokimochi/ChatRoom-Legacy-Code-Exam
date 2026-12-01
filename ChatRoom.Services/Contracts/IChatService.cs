using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>
        /// Returns the basic room information (including the owner id),
        /// or <c>null</c> when the room does not exist.
        /// </summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>
        /// Returns the room messages and members for the details page,
        /// or <c>null</c> when the room does not exist.
        /// </summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>
        /// Creates a room owned by <paramref name="ownerId"/>, adds the owner
        /// as its first member and returns the new room id.
        /// </summary>
        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);

        Task<bool> DeleteChatRoomAsync(int chatRoomId);
    }
}
