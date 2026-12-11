using System.Collections.Generic;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Tests.Stubs
{
    /// <summary>Hand-written stub: returns a configured result and records every call.</summary>
    public class StubUserService : IUserService
    {
        public MembershipResult ResultToReturn { get; set; } = MembershipResult.Success;

        public UserFormModel Candidates { get; set; } = new UserFormModel();

        public List<string> Calls { get; } = new List<string>();

        public Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            this.Calls.Add($"GetUsersToAdd:{chatRoomId}");
            return Task.FromResult(this.Candidates);
        }

        public Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            this.Calls.Add($"GetUsersToRemove:{chatRoomId}");
            return Task.FromResult(this.Candidates);
        }

        public Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            this.Calls.Add($"Add:{chatRoomId}:{userId}:{currentUserId}");
            return Task.FromResult(this.ResultToReturn);
        }

        public Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            this.Calls.Add($"Remove:{chatRoomId}:{userId}:{currentUserId}");
            return Task.FromResult(this.ResultToReturn);
        }
    }
}
