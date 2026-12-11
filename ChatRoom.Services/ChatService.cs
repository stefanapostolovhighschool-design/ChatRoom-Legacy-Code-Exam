using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public Task<bool> ExistsAsync(int chatRoomId)
            => this.dbContext.ChatRooms.AnyAsync(c => c.Id == chatRoomId);

        public Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        public Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.Owner.UserName,
                    OwnerId = c.OwnerId,
                })
                .FirstOrDefaultAsync();

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            return await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    CurrentUser = currentUserName,
                    OwnerId = c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .Select(m => m.ChatUser.UserName)
                        .OrderBy(name => name)
                        .ToList(),
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> SaveChatRoomAsync(string name, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = name,
                OwnerId = ownerId,
            };

            // The owner is also the first member; both rows are saved in one transaction.
            room.Members.Add(new ChatRoomUser { ChatUserId = ownerId });

            await this.dbContext.ChatRooms.AddAsync(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<bool> EditChatRoomAsync(int chatRoomId, string name)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            room.Name = name;
            await this.dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            // Load dependents so the cascade is applied by EF Core for every provider
            // (the InMemory provider does not cascade to untracked rows).
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(c => c.Members)
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == chatRoomId);

            if (room == null)
            {
                return false;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return true;
        }
    }
}
