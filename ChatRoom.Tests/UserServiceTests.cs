using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private const int MissingRoomId = 999;
        private const string MissingUserId = "missing-user-id";

        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Arrange: GuestUser and GuestUserTwo are already members of London
            Data.ChatRoom room = this.testDb.LondonChatRoom;

            // Act
            UserFormModel model = await this.userService.GetUsersToAddAsync(room.Id);

            // Assert
            Assert.That(model, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(model.Id, Is.EqualTo(room.Id));
                Assert.That(model.RoomName, Is.EqualTo(room.Name));
                Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
                Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
            }
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            UserFormModel model = await this.userService.GetUsersToAddAsync(MissingRoomId);

            Assert.That(model, Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string mariaId = this.testDb.UserMaria.Id;

            // Act
            MembershipResult result = await this.userService.AddUserToRoomAsync(roomId, mariaId, ownerId);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            UserFormModel usersToAdd = await new UserService(assertContext).GetUsersToAddAsync(roomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(
                    await assertContext.ChatRoomsUsers
                        .Where(cu => cu.ChatRoomId == roomId)
                        .Select(cu => cu.ChatUserId)
                        .ToListAsync(),
                    Is.EquivalentTo(new[] { ownerId, this.testDb.GuestUserTwo.Id, mariaId }));
                Assert.That(usersToAdd.Users, Is.Empty, "Maria must no longer be offered for addition.");
                Assert.That(
                    await assertContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == this.testDb.UniChatRoom.Id && cu.ChatUserId == mariaId),
                    Is.False,
                    "Other rooms must not be affected.");
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateAdd_DoesNotCreateSecondMembership()
        {
            // Arrange: GuestUserTwo is already a member of London
            int roomId = this.testDb.LondonChatRoom.Id;
            string memberId = this.testDb.GuestUserTwo.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, memberId, this.testDb.GuestUser.Id);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
                Assert.That(
                    await assertContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == memberId),
                    Is.EqualTo(1));
                Assert.That(await assertContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId), Is.EqualTo(2));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwner_CannotAddUsers()
        {
            // Arrange: GuestUserTwo is a member, but not the owner of London
            int roomId = this.testDb.LondonChatRoom.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(
                    await assertContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatUserId == this.testDb.UserMaria.Id),
                    Is.False);
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingRoom_ReturnsRoomNotFound()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(MissingRoomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingUser_ReturnsUserNotFound()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult missingUser = await this.userService
                .AddUserToRoomAsync(roomId, MissingUserId, this.testDb.GuestUser.Id);
            MembershipResult nullUser = await this.userService
                .AddUserToRoomAsync(roomId, null, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
                Assert.That(nullUser, Is.EqualTo(MembershipResult.UserNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Arrange: London is owned by GuestUser; GuestUserTwo is the only other member
            Data.ChatRoom room = this.testDb.LondonChatRoom;

            // Act
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(room.Id);

            // Assert
            Assert.That(model, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(model.Id, Is.EqualTo(room.Id));
                Assert.That(model.RoomName, Is.EqualTo(room.Name));
                Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
                Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            }
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(MissingRoomId);

            Assert.That(model, Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string memberId = this.testDb.GuestUserTwo.Id;

            // Act
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(roomId, memberId, ownerId);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            UserFormModel usersToRemove = await new UserService(assertContext).GetUsersToRemoveAsync(roomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(
                    await assertContext.ChatRoomsUsers
                        .Where(cu => cu.ChatRoomId == roomId)
                        .Select(cu => cu.ChatUserId)
                        .ToListAsync(),
                    Is.EqualTo(new[] { ownerId }));
                Assert.That(usersToRemove.Users, Is.Empty);
                Assert.That(
                    await assertContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == this.testDb.UniChatRoom.Id && cu.ChatUserId == memberId),
                    Is.True,
                    "Memberships in other rooms must not be removed.");
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwner_CannotRemoveUsers()
        {
            // Arrange: GuestUser is a member, but not the owner of the Uni room
            int roomId = this.testDb.UniChatRoom.Id;
            string ownerId = this.testDb.GuestUserTwo.Id;

            // Act
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, ownerId, this.testDb.GuestUser.Id);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(await assertContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId), Is.EqualTo(2));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_Owner_CannotBeRemoved()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
                Assert.That(
                    await this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == ownerId),
                    Is.True);
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NotMember_ReturnsNotMember()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_MissingRoomOrUser_ReturnsNotFound()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult missingRoom = await this.userService
                .RemoveUserFromRoomAsync(MissingRoomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, MissingUserId, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
                Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }
    }
}
