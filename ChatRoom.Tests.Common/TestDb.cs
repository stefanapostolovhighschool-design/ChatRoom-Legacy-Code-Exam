using System;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private string uniqueDbName;

        public TestDb()
        {
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
            this.SeedDatabase();
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            
            optionsBuilder.UseInMemoryDatabase(uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private void SeedDatabase()
        {
            ApplicationDbContext dbContext = this.CreateDbContext();
            PasswordHasher<ChatUser> hasher = new PasswordHasher<ChatUser>();
            UpperInvariantLookupNormalizer normalizer = new UpperInvariantLookupNormalizer();

            // Users are added synchronously with a hashed password and normalized names,
            // which is what UserManager.CreateAsync does, without blocking on async code.
            void CreateUser(ChatUser user)
            {
                user.NormalizedUserName = normalizer.NormalizeName(user.UserName);
                user.NormalizedEmail = normalizer.NormalizeEmail(user.Email);
                user.PasswordHash = hasher.HashPassword(user, user.UserName!);
                user.SecurityStamp = Guid.NewGuid().ToString();
                dbContext.Users.Add(user);
            }

            // Create GuestUser
            this.GuestUser = new ChatUser
            {
                UserName = $"guest{DateTime.Now.Ticks.ToString().Substring(10)}",
                Email = "guest@mail.com",
            };
            CreateUser(this.GuestUser);

            // Create GuestUserTwo
            this.GuestUserTwo = new ChatUser
            {
                UserName = $"guestTwo{DateTime.Now.Ticks.ToString().Substring(10)}",
                Email = "guestTwo@mail.com",
            };
            CreateUser(this.GuestUserTwo);

            // Create UserMaria
            this.UserMaria = new ChatUser
            {
                UserName = $"Maria{DateTime.Now.Ticks.ToString().Substring(10)}",
                Email = "maria@mail.com",
            };
            CreateUser(this.UserMaria);

            // GuestUser has LondonChatRoom
            this.LondonChatRoom = new Data.ChatRoom
            {
                Id = 1,
                Name = "Our Journey to London",
                OwnerId = this.GuestUser.Id,
            };
            dbContext.Add(this.LondonChatRoom);

            // GuestUserTwo has UniChatRoom
            this.UniChatRoom = new Data.ChatRoom
            {
                Id = 2,
                Name = "Informatics University Group",
                OwnerId = this.GuestUserTwo.Id,
            };
            dbContext.Add(this.UniChatRoom);

            dbContext.AddRange(new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            });

            dbContext.SaveChanges();
            dbContext.Dispose();
        }
    }
}
