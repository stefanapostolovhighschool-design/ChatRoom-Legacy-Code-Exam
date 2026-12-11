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
            Assert.That(details.Id, Is.EqualTo(room.Id));
            Assert.That(details.Name, Is.EqualTo(room.Name));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(details.Messages.Select(m => m.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(details.Members,
                Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(details.Members, Is.Ordered);
        }

        [Test]
        public async Task Test_GetChatDetails_EmptyRoomHasNoMessagesAndOnlyOwner()
        {
            int roomId = await this.chatService.SaveChatRoomAsync("Empty room", this.testDb.UserMaria.Id);

            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(roomId, this.testDb.UserMaria.Id);

            Assert.That(details.Messages, Is.Empty);
            Assert.That(details.Members, Is.EqualTo(new[] { this.testDb.UserMaria.UserName }));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsOwner()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(await this.chatService.GetChatRoomAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_ExistsAndIsMember_ReturnCorrectValues()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.ExistsAsync(roomId), Is.True);
            Assert.That(await this.chatService.ExistsAsync(999), Is.False);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            string ownerId = this.testDb.UserMaria.Id;
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            // Act
            int newId = await this.chatService.SaveChatRoomAsync("Maria's room", ownerId);

            // Assert: check persisted state through a fresh context
            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            Data.ChatRoom saved = await verify.ChatRooms
                .Include(c => c.Members)
                .SingleAsync(c => c.Id == newId);

            Assert.That(await verify.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));
            Assert.That(saved.Name, Is.EqualTo("Maria's room"));
            Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
            Assert.That(saved.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { ownerId }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "Bye",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            Assert.That(deleted, Is.True);
            Assert.That(await verify.ChatRooms.AnyAsync(c => c.Id == roomId), Is.False);
            Assert.That(await verify.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
            Assert.That(await verify.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);
            Assert.That(await verify.ChatRooms.AnyAsync(c => c.Id == this.testDb.UniChatRoom.Id), Is.True);
            Assert.That(await verify.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == this.testDb.UniChatRoom.Id), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_DeleteChatRoom_MissingRoomReturnsFalse()
        {
            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            Assert.That(deleted, Is.False);
            Assert.That(await verify.ChatRooms.CountAsync(), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            int roomId = this.testDb.UniChatRoom.Id;

            bool edited = await this.chatService.EditChatRoomAsync(roomId, "Renamed group");

            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            Data.ChatRoom room = await verify.ChatRooms.SingleAsync(c => c.Id == roomId);
            Assert.That(edited, Is.True);
            Assert.That(room.Name, Is.EqualTo("Renamed group"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(await this.chatService.EditChatRoomAsync(999, "Nope"), Is.False);
        }
    }
}
