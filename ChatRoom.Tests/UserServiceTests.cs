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
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        private async Task<string[]> MemberIdsAsync(int roomId)
        {
            using ApplicationDbContext verify = this.testDb.CreateDbContext();
            return await verify.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == roomId)
                .Select(cu => cu.ChatUserId)
                .ToArrayAsync();
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_CandidateLists_ForRoomWithOnlyOwner()
        {
            var chatService = new ChatService(this.dbContext);
            int roomId = await chatService.SaveChatRoomAsync("Solo", this.testDb.UserMaria.Id);

            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(roomId);
            UserFormModel toRemove = await this.userService.GetUsersToRemoveAsync(roomId);

            Assert.That(toAdd.Users.Select(u => u.Id),
                Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id }));
            Assert.That(toRemove.Users, Is.Empty);
        }

        [Test]
        public async Task Test_GetUsersToAdd_MissingRoomReturnsNull()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MemberIdsAsync(roomId), Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id, this.testDb.UserMaria.Id,
            }));

            UserFormModel candidates = await this.userService.GetUsersToAddAsync(roomId);
            Assert.That(candidates.Users, Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateIsRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That((await this.MemberIdsAsync(roomId)).Length, Is.EqualTo(2));
        }

        [Test]
        public async Task Test_AddUserToRoom_SameUserTwice_AddsOnce()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;

            MembershipResult first = await this.userService.AddUserToRoomAsync(roomId, mariaId, this.testDb.GuestUser.Id);
            MembershipResult second = await this.userService.AddUserToRoomAsync(roomId, mariaId, this.testDb.GuestUser.Id);

            Assert.That(first, Is.EqualTo(MembershipResult.Success));
            Assert.That(second, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That((await this.MemberIdsAsync(roomId)).Count(id => id == mariaId), Is.EqualTo(1));
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoomOrUser()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.userService.AddUserToRoomAsync(999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id),
                Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.userService.AddUserToRoomAsync(roomId, "missing-user", this.testDb.GuestUser.Id),
                Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.userService.AddUserToRoomAsync(roomId, null, this.testDb.GuestUser.Id),
                Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That((await this.MemberIdsAsync(roomId)).Length, Is.EqualTo(2));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwnerCannotAdd()
        {
            // GuestUserTwo is a member of London but GuestUser owns it.
            int roomId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MemberIdsAsync(roomId), Does.Not.Contain(this.testDb.UserMaria.Id));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            // Members except the owner; Maria is not a member.
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MemberIdsAsync(roomId), Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
            // Other rooms keep their members.
            Assert.That((await this.MemberIdsAsync(this.testDb.UniChatRoom.Id)).Length, Is.EqualTo(2));

            UserFormModel candidates = await this.userService.GetUsersToRemoveAsync(roomId);
            Assert.That(candidates.Users, Is.Empty);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRequestsChangeNothing()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            Assert.That(await this.userService.RemoveUserFromRoomAsync(999, this.testDb.GuestUserTwo.Id, ownerId),
                Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.userService.RemoveUserFromRoomAsync(roomId, "missing-user", ownerId),
                Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.userService.RemoveUserFromRoomAsync(roomId, this.testDb.UserMaria.Id, ownerId),
                Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId),
                Is.EqualTo(MembershipResult.CannotRemoveOwner));

            Assert.That(await this.MemberIdsAsync(roomId),
                Is.EquivalentTo(new[] { ownerId, this.testDb.GuestUserTwo.Id }));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwnerCannotRemove()
        {
            // GuestUser is a member of Uni, which GuestUserTwo owns.
            int roomId = this.testDb.UniChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That((await this.MemberIdsAsync(roomId)).Length, Is.EqualTo(2));
        }
    }
}
