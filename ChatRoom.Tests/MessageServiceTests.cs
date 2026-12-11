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
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUserTwo.Id;

            int messageId = await this.messageService.SaveMessageAsync(roomId, ownerId, "Hello from tests");

            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            Message saved = await verify.Messages.SingleAsync(m => m.Id == messageId);
            Assert.That(saved.Content, Is.EqualTo("Hello from tests"));
            Assert.That(saved.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
            Assert.That(await verify.Messages.CountAsync(), Is.EqualTo(1));
        }
    }
}
