using System.Collections.Generic;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;

namespace ChatRoom.Tests.Stubs
{
    public class StubMessageService : IMessageService
    {
        public List<(int RoomId, string OwnerId, string Content)> Saved { get; } = new();

        public Task<int> SaveMessageAsync(int chatRoomId, string ownerId, string content)
        {
            this.Saved.Add((chatRoomId, ownerId, content));
            return Task.FromResult(this.Saved.Count);
        }
    }
}
