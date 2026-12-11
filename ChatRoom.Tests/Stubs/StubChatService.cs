using System.Collections.Generic;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Tests.Stubs
{
    /// <summary>Hand-written stub: returns configured data and records write calls.</summary>
    public class StubChatService : IChatService
    {
        public ChatRoomModel Room { get; set; }

        public HashSet<string> MemberIds { get; } = new HashSet<string>();

        public int? DeletedRoomId { get; private set; }

        public (int RoomId, string Name)? EditedRoom { get; private set; }

        public (string Name, string OwnerId)? SavedRoom { get; private set; }

        public Task<bool> ExistsAsync(int chatRoomId)
            => Task.FromResult(this.Room != null && this.Room.Id == chatRoomId);

        public Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => Task.FromResult(this.Room != null && this.Room.Id == chatRoomId && this.MemberIds.Contains(userId));

        public Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => Task.FromResult(this.Room != null && this.Room.Id == chatRoomId ? this.Room : null);

        public Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
            => Task.FromResult(this.Room == null ? null : new ChatRoomViewModel
            {
                Id = this.Room.Id,
                Name = this.Room.Name,
                OwnerId = this.Room.OwnerId,
            });

        public Task<int> SaveChatRoomAsync(string name, string ownerId)
        {
            this.SavedRoom = (name, ownerId);
            return Task.FromResult(42);
        }

        public Task<bool> EditChatRoomAsync(int chatRoomId, string name)
        {
            this.EditedRoom = (chatRoomId, name);
            return Task.FromResult(true);
        }

        public Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            this.DeletedRoomId = chatRoomId;
            return Task.FromResult(true);
        }
    }
}
