using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;

namespace ChatRoom.Tests.Stubs
{
    public class StubHomeService : IHomeService
    {
        public HomeViewModel Model { get; set; } = new HomeViewModel();

        public string RequestedUserId { get; private set; }

        public Task<HomeViewModel> GetUserRoomsAsync(string userId)
        {
            this.RequestedUserId = userId;
            return Task.FromResult(this.Model);
        }
    }
}
