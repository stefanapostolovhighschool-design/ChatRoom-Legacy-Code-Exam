using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>Returns the room with its owner, or null when it does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>Returns the room's messages and members, or null when it does not exist.</summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>Creates a room owned by <paramref name="ownerId"/>, who also becomes its first member.</summary>
        Task<int> SaveChatRoomAsync(string name, string ownerId);

        Task<bool> EditChatRoomAsync(int chatRoomId, string name);

        /// <summary>Deletes the room together with its messages and memberships.</summary>
        Task<bool> DeleteChatRoomAsync(int chatRoomId);
    }
}
