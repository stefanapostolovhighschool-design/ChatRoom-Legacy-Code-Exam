using System.Collections.Generic;
using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;
using ChatRoom.Tests.Stubs;
using ChatRoom.WebApp.Controllers;

using Microsoft.AspNetCore.Mvc;

using NUnit.Framework;

namespace ChatRoom.Tests.Controllers
{
    [TestFixture]
    public class HomeControllerTests
    {
        [Test]
        public async Task Index_SignedIn_ShowsRoomsOfCurrentUser()
        {
            var homeService = new StubHomeService
            {
                Model = new HomeViewModel { ChatRooms = new List<ChatRoomModel> { new ChatRoomModel { Id = 1, Name = "R" } } },
            };
            using HomeController controller = new HomeController(homeService).WithUser("user-1");

            IActionResult result = await controller.Index();

            Assert.That((result as ViewResult)?.Model, Is.SameAs(homeService.Model));
            Assert.That(homeService.RequestedUserId, Is.EqualTo("user-1"));
        }

        [Test]
        public async Task Index_Anonymous_DoesNotQueryRooms()
        {
            var homeService = new StubHomeService();
            using HomeController controller = new HomeController(homeService).WithUser(null);

            IActionResult result = await controller.Index();

            Assert.That((result as ViewResult)?.Model, Is.Null);
            Assert.That(homeService.RequestedUserId, Is.Null);
        }
    }
}
