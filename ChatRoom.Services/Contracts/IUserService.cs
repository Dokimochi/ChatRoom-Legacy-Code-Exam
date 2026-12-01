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
    }
}
