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
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            Data.ChatRoom room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUserTwo.Id },
                new Message { Content = "Other room", ChatRoomId = this.testDb.UniChatRoom.Id, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(details, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(details.Id, Is.EqualTo(room.Id));
                Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
                Assert.That(
                    details.Messages.Select(m => m.Owner),
                    Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
                Assert.That(
                    details.Members,
                    Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            }
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_Exists_ReturnsCorrectResult()
        {
            bool existing = await this.chatService.ExistsAsync(this.testDb.LondonChatRoom.Id);
            bool missing = await this.chatService.ExistsAsync(999);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existing, Is.True);
                Assert.That(missing, Is.False);
            }
        }

        [Test]
        public async Task Test_IsMember_ReturnsCorrectResult()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            bool member = await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id);
            bool notMember = await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id);
            bool missingRoom = await this.chatService.IsMemberAsync(999, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(member, Is.True);
                Assert.That(notMember, Is.False);
                Assert.That(missingRoom, Is.False);
            }
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsCorrectInfo()
        {
            Data.ChatRoom room = this.testDb.UniChatRoom;

            ChatRoomModel model = await this.chatService.GetChatRoomAsync(room.Id);

            Assert.That(model, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(model.Id, Is.EqualTo(room.Id));
                Assert.That(model.Name, Is.EqualTo(room.Name));
                Assert.That(model.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
                Assert.That(model.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            }
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsNullForMissingRoom()
        {
            ChatRoomModel model = await this.chatService.GetChatRoomAsync(999);

            Assert.That(model, Is.Null);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            string ownerId = this.testDb.UserMaria.Id;
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Book Club" };

            // Act
            int newRoomId = await this.chatService.SaveChatRoomAsync(model, ownerId);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            Data.ChatRoom savedRoom = await assertContext.ChatRooms
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.Id == newRoomId);

            Assert.That(savedRoom, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await assertContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));
                Assert.That(savedRoom.Name, Is.EqualTo("Book Club"));
                Assert.That(savedRoom.OwnerId, Is.EqualTo(ownerId));
                Assert.That(savedRoom.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { ownerId }));
            }
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "Message to delete",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted, Is.True);
                Assert.That(await assertContext.ChatRooms.AnyAsync(c => c.Id == roomId), Is.False);
                Assert.That(await assertContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
                Assert.That(await assertContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);
                Assert.That(
                    await assertContext.ChatRooms.AnyAsync(c => c.Id == this.testDb.UniChatRoom.Id),
                    Is.True,
                    "Other rooms must not be deleted.");
                Assert.That(
                    await assertContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == this.testDb.UniChatRoom.Id),
                    Is.EqualTo(2),
                    "Memberships of other rooms must not be deleted.");
            }
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsFalseForMissingRoom()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted, Is.False);
                Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
            }
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Our Trip to Paris" };

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(roomId, model);

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            Data.ChatRoom editedRoom = await assertContext.ChatRooms.FindAsync(roomId);
            Data.ChatRoom otherRoom = await assertContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(edited, Is.True);
                Assert.That(editedRoom.Name, Is.EqualTo("Our Trip to Paris"));
                Assert.That(editedRoom.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(otherRoom.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            }
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsFalseForMissingRoom()
        {
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Does not exist" };

            bool edited = await this.chatService.EditChatRoomAsync(999, model);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(edited, Is.False);
                Assert.That(await this.dbContext.ChatRooms.AnyAsync(c => c.Name == "Does not exist"), Is.False);
            }
        }
    }
}
