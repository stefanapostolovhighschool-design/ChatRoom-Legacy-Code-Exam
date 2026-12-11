using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            string roomName = await this.GetRoomNameAsync(chatRoomId);
            if (roomName == null)
            {
                return null;
            }

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => !this.dbContext.ChatRoomsUsers
                    .Any(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == u.Id))
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel { Id = u.Id, UserName = u.UserName })
                .ToListAsync();

            return new UserFormModel { Id = chatRoomId, RoomName = roomName, Users = users };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            var room = await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new { c.Name, c.OwnerId })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return null;
            }

            // The owner manages the room and cannot be removed from it.
            var users = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                .Select(cu => new UserModel { Id = cu.ChatUser.Id, UserName = cu.ChatUser.UserName })
                .OrderBy(u => u.UserName)
                .ToListAsync();

            return new UserFormModel { Id = chatRoomId, RoomName = room.Name, Users = users };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return MembershipResult.AlreadyMember;
            }

            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                this.dbContext.ChangeTracker.Clear();

                // Only a concurrent request that already added the same membership is expected here
                // (the composite key rejects the duplicate); any other failure is a real error.
                if (await this.IsMemberAsync(chatRoomId, userId))
                {
                    return MembershipResult.AlreadyMember;
                }

                throw;
            }

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        // Checks the room exists, the current user owns it and the target user exists.
        // Ownership is checked before the target user so non-owners learn nothing about users.
        private async Task<MembershipResult> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (string.IsNullOrEmpty(currentUserId) || ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (string.IsNullOrEmpty(userId) || !await this.dbContext.Users.AnyAsync(u => u.Id == userId))
            {
                return MembershipResult.UserNotFound;
            }

            return MembershipResult.Success;
        }

        private Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        private Task<string> GetRoomNameAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync();
    }
}
