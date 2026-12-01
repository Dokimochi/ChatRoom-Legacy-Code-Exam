using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        /// <summary>
        /// Returns the users who are not members of the room yet,
        /// or <c>null</c> when the room does not exist.
        /// </summary>
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId);

        /// <summary>
        /// Returns the members of the room that can be removed (everyone except
        /// the owner), or <c>null</c> when the room does not exist.
        /// </summary>
        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId);

        /// <summary>
        /// Adds <paramref name="userId"/> to the room when
        /// <paramref name="currentUserId"/> is the room owner.
        /// </summary>
        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        /// <summary>
        /// Removes <paramref name="userId"/> from the room when
        /// <paramref name="currentUserId"/> is the room owner.
        /// </summary>
        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
