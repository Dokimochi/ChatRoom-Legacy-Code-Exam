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

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            var room = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new { c.Name, c.OwnerId })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return null;
            }

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = room.Name,
                Users = await this.dbContext.ChatRoomsUsers
                    .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                    .OrderBy(cu => cu.ChatUser.UserName)
                    .Select(cu => new UserModel
                    {
                        Id = cu.ChatUserId,
                        UserName = cu.ChatUser.UserName,
                    })
                    .ToListAsync(),
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? error = await this.ValidateRequestAsync(chatRoomId, userId, currentUserId);
            if (error.HasValue)
            {
                return error.Value;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return MembershipResult.AlreadyMember;
            }

            await this.dbContext.ChatRoomsUsers.AddAsync(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });

            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? error = await this.ValidateRequestAsync(chatRoomId, userId, currentUserId);
            if (error.HasValue)
            {
                return error.Value;
            }

            // The owner must stay a member, otherwise they lose access to their own room.
            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        /// <summary>
        /// Checks that the room exists, that the current user owns it and that the
        /// selected user exists. Returns <c>null</c> when the request is valid.
        /// </summary>
        private async Task<MembershipResult?> ValidateRequestAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (currentUserId == null || ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (userId == null || !await this.dbContext.Users.AnyAsync(u => u.Id == userId))
            {
                return MembershipResult.UserNotFound;
            }

            return null;
        }

        private async Task<bool> IsMemberAsync(int chatRoomId, string userId)
        {
            return await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
        }
    }
}
