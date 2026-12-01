using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            int messagesBefore = await this.dbContext.Messages.CountAsync();

            // Act
            int messageId = await this.messageService.SaveMessageAsync(roomId, ownerId, "Exam is on Friday!");

            // Assert
            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            Message saved = await assertContext.Messages.FindAsync(messageId);

            Assert.That(saved, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await assertContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));
                Assert.That(saved.Content, Is.EqualTo("Exam is on Friday!"));
                Assert.That(saved.ChatRoomId, Is.EqualTo(roomId));
                Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
            }
        }

        [Test]
        public async Task Test_SaveMessage_AddsSeparateMessagesForEachCall()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            int firstId = await this.messageService.SaveMessageAsync(roomId, this.testDb.GuestUser.Id, "Hi");
            int secondId = await this.messageService.SaveMessageAsync(roomId, this.testDb.GuestUserTwo.Id, "Hello");

            await using ApplicationDbContext assertContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondId, Is.Not.EqualTo(firstId));
                Assert.That(await assertContext.Messages.CountAsync(m => m.ChatRoomId == roomId), Is.EqualTo(2));
                Assert.That((await assertContext.Messages.FindAsync(secondId)).OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            }
        }
    }
}
