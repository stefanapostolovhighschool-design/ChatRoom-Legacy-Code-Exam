using System.Collections.Generic;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class UserFormModel
    {
        /// <summary>The chat room id.</summary>
        public int Id { get; set; }

        public string RoomName { get; set; }

        public ICollection<UserModel> Users { get; set; } = new List<UserModel>();
    }
}
