using System.Threading.Tasks;

using ChatRoom.Services.Models.Home;

namespace ChatRoom.Services.Contracts
{
    public interface IHomeService
    {
        /// <summary>
        /// Returns the rooms in which the given user is a member.
        /// </summary>
        Task<HomeViewModel> GetUserRoomsAsync(string userId);
    }
}
