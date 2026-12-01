using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.User;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            string roomName = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync();

            if (roomName == null)
            {
                return null;
            }

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = roomName,
                Users = await this.dbContext.Users
                    .Where(u => !u.IsMemberOf.Any(m => m.ChatRoomId == chatRoomId))
                    .OrderBy(u => u.UserName)
                    .Select(u => new UserModel
                    {
                        Id = u.Id,
                        UserName = u.UserName,
                    })
                    .ToListAsync(),
            };
        }
    }
}
