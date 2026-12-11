using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Tests.Stubs;
using ChatRoom.WebApp.Controllers;
using ChatRoom.WebApp.Models.Message;

using Microsoft.AspNetCore.Mvc;

using NUnit.Framework;

namespace ChatRoom.Tests.Controllers
{
    [TestFixture]
    public class MessagesControllerTests
    {
        private const int RoomId = 3;

        private StubChatService chatService;
        private StubMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new StubChatService
            {
                Room = new ChatRoomModel { Id = RoomId, Name = "Room", OwnerId = "owner" },
            };
            this.chatService.MemberIds.Add("member");
            this.messageService = new StubMessageService();
        }

        private MessagesController CreateController(string userId)
            => new MessagesController(this.messageService, this.chatService).WithUser(userId);

        [Test]
        public async Task Create_Member_SavesMessageAndRedirectsToRoom()
        {
            using MessagesController controller = this.CreateController("member");

            IActionResult result = await controller.Create(RoomId, new MessageFormModel { NewMessage = "Hi" });

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect?.ActionName, Is.EqualTo("Details"));
            Assert.That(redirect?.RouteValues["id"], Is.EqualTo(RoomId));
            Assert.That(this.messageService.Saved, Is.EqualTo(new[] { (RoomId, "member", "Hi") }));
        }

        [Test]
        public async Task Create_NonMember_ReturnsUnauthorizedAndSavesNothing()
        {
            using MessagesController controller = this.CreateController("stranger");

            IActionResult result = await controller.Create(RoomId, new MessageFormModel { NewMessage = "Hi" });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(this.messageService.Saved, Is.Empty);
        }

        [Test]
        public async Task Create_MissingRoom_ReturnsNotFound()
        {
            using MessagesController controller = this.CreateController("member");

            IActionResult result = await controller.Create(999, new MessageFormModel { NewMessage = "Hi" });

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            Assert.That(this.messageService.Saved, Is.Empty);
        }

        [Test]
        public async Task Create_InvalidModel_StoresErrorAndSavesNothing()
        {
            using MessagesController controller = this.CreateController("member");
            controller.ModelState.AddModelError("NewMessage", "Message must be with a minimum length of 1");

            IActionResult result = await controller.Create(RoomId, new MessageFormModel());

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(controller.TempData["Error"], Is.EqualTo("Message must be with a minimum length of 1"));
            Assert.That(this.messageService.Saved, Is.Empty);
        }
    }
}
