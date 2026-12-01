using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            // Arrange: GuestUser is a member of both rooms, but owns only London
            Data.ChatRoom london = this.testDb.LondonChatRoom;
            Data.ChatRoom uni = this.testDb.UniChatRoom;

            // Act
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            // Assert
            Assert.That(model.ChatRooms, Has.Count.EqualTo(2));

            ChatRoomModel londonModel = model.ChatRooms.Single(c => c.Id == london.Id);
            ChatRoomModel uniModel = model.ChatRooms.Single(c => c.Id == uni.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(londonModel.Name, Is.EqualTo(london.Name));
                Assert.That(londonModel.Owner, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(londonModel.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(uniModel.Name, Is.EqualTo(uni.Name));
                Assert.That(uniModel.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
                Assert.That(uniModel.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            }
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsEmptyListForUserWithoutRooms()
        {
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(model.ChatRooms, Is.Empty);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsOnlyRoomsWhereUserIsMember()
        {
            // Arrange: Maria joins only the London room
            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = this.testDb.LondonChatRoom.Id,
                ChatUserId = this.testDb.UserMaria.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            // Assert
            Assert.That(model.ChatRooms.Select(c => c.Id), Is.EqualTo(new[] { this.testDb.LondonChatRoom.Id }));
        }
    }
}
