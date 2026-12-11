using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Tests.Stubs;
using ChatRoom.WebApp.Controllers;
using ChatRoom.WebApp.Models.ChatRoom;

using Microsoft.AspNetCore.Mvc;

using NUnit.Framework;

namespace ChatRoom.Tests.Controllers
{
    /// <summary>
    /// Controller tests isolated from the database through stubbed service interfaces.
    /// They cover request handling: authorization checks and mapping service results to HTTP responses.
    /// </summary>
    [TestFixture]
    public class ChatRoomControllerTests
    {
        private const string OwnerId = "owner-id";
        private const string OtherUserId = "other-id";
        private const int RoomId = 7;

        private StubChatService chatService;
        private StubUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new StubChatService
            {
                Room = new ChatRoomModel { Id = RoomId, Name = "Room", Owner = "owner", OwnerId = OwnerId },
            };
            this.chatService.MemberIds.Add(OwnerId);
            this.userService = new StubUserService();
        }

        private ChatRoomController CreateController(string userId)
            => new ChatRoomController(this.chatService, this.userService).WithUser(userId);

        [Test]
        public async Task AddUserPost_Success_RedirectsToDetailsAndPassesCurrentUser()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.AddUser("new-user", new UserFormModel { Id = RoomId });

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.Details)));
            Assert.That(redirect.RouteValues["id"], Is.EqualTo(RoomId));
            Assert.That(this.userService.Calls, Is.EqualTo(new[] { $"Add:{RoomId}:new-user:{OwnerId}" }));
        }

        [Test]
        public async Task AddUserPost_NotOwner_ReturnsUnauthorized()
        {
            this.userService.ResultToReturn = MembershipResult.NotOwner;
            using ChatRoomController controller = this.CreateController(OtherUserId);

            IActionResult result = await controller.AddUser("new-user", new UserFormModel { Id = RoomId });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(this.userService.Calls, Is.EqualTo(new[] { $"Add:{RoomId}:new-user:{OtherUserId}" }));
        }

        [TestCase(MembershipResult.RoomNotFound)]
        [TestCase(MembershipResult.UserNotFound)]
        public async Task AddUserPost_InvalidRoomOrUser_ReturnsNotFound(MembershipResult serviceResult)
        {
            this.userService.ResultToReturn = serviceResult;
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.AddUser("x", new UserFormModel { Id = RoomId });

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task AddUserPost_Duplicate_RedirectsBackToListWithError()
        {
            this.userService.ResultToReturn = MembershipResult.AlreadyMember;
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.AddUser("member", new UserFormModel { Id = RoomId });

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.AddUser)));
            Assert.That(redirect.RouteValues["chatRoomId"], Is.EqualTo(RoomId));
            Assert.That(controller.TempData["Error"], Does.Contain("already a member"));
        }

        [Test]
        public async Task RemoveUserPost_Owner_RedirectsBackToRemoveListWithError()
        {
            this.userService.ResultToReturn = MembershipResult.CannotRemoveOwner;
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.RemoveUser(OwnerId, new UserFormModel { Id = RoomId });

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.RemoveUser)));
            Assert.That(controller.TempData["Error"], Does.Contain("owner cannot be removed"));
            Assert.That(this.userService.Calls, Is.EqualTo(new[] { $"Remove:{RoomId}:{OwnerId}:{OwnerId}" }));
        }

        [Test]
        public async Task RemoveUserPost_Success_RedirectsToDetails()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.RemoveUser("member", new UserFormModel { Id = RoomId });

            Assert.That((result as RedirectToActionResult)?.ActionName, Is.EqualTo(nameof(ChatRoomController.Details)));
        }

        [Test]
        public async Task AddUserGet_NonOwner_ReturnsUnauthorizedWithoutLoadingCandidates()
        {
            using ChatRoomController controller = this.CreateController(OtherUserId);

            IActionResult result = await controller.AddUser(RoomId);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(this.userService.Calls, Is.Empty);
        }

        [Test]
        public async Task RemoveUserGet_Owner_ShowsCandidatesFromService()
        {
            this.userService.Candidates = new UserFormModel { Id = RoomId, RoomName = "Room" };
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.RemoveUser(RoomId);

            var view = result as ViewResult;
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(this.userService.Candidates));
            Assert.That(this.userService.Calls, Is.EqualTo(new[] { $"GetUsersToRemove:{RoomId}" }));
        }

        [Test]
        public async Task RemoveUserGet_MissingRoom_ReturnsNotFound()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.RemoveUser(999);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            Assert.That(this.userService.Calls, Is.Empty);
        }

        [Test]
        public async Task DeletePost_NonOwner_ReturnsUnauthorizedAndDoesNotDelete()
        {
            using ChatRoomController controller = this.CreateController(OtherUserId);

            IActionResult result = await controller.Delete(new ChatRoomModel { Id = RoomId });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(this.chatService.DeletedRoomId, Is.Null);
        }

        [Test]
        public async Task DeletePost_Owner_DeletesAndRedirectsHome()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.Delete(new ChatRoomModel { Id = RoomId });

            Assert.That((result as RedirectToActionResult)?.ControllerName, Is.EqualTo("Home"));
            Assert.That(this.chatService.DeletedRoomId, Is.EqualTo(RoomId));
        }

        [Test]
        public async Task EditPost_InvalidModel_ReturnsViewWithoutSaving()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);
            controller.ModelState.AddModelError("Name", "Too short");
            var model = new ChatRoomFormModel { Name = "a" };

            IActionResult result = await controller.Edit(RoomId, model);

            Assert.That((result as ViewResult)?.Model, Is.SameAs(model));
            Assert.That(this.chatService.EditedRoom, Is.Null);
        }

        [Test]
        public async Task EditPost_NonOwner_IsRejectedBeforeValidation()
        {
            using ChatRoomController controller = this.CreateController(OtherUserId);
            controller.ModelState.AddModelError("Name", "Too short");

            IActionResult result = await controller.Edit(RoomId, new ChatRoomFormModel { Name = "a" });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(this.chatService.EditedRoom, Is.Null);
        }

        [Test]
        public async Task CreatePost_Valid_SavesWithCurrentUserAsOwner()
        {
            using ChatRoomController controller = this.CreateController(OtherUserId);

            IActionResult result = await controller.Create(new ChatRoomFormModel { Name = "New room" });

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(this.chatService.SavedRoom, Is.EqualTo(("New room", OtherUserId)));
        }

        [Test]
        public async Task Details_NonMember_ReturnsUnauthorized()
        {
            using ChatRoomController controller = this.CreateController(OtherUserId);

            IActionResult result = await controller.Details(RoomId);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
        }

        [Test]
        public async Task Details_MissingRoom_ReturnsNotFound()
        {
            using ChatRoomController controller = this.CreateController(OwnerId);

            IActionResult result = await controller.Details(999);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }
    }
}
