namespace ChatRoom.Services.Models.ChatRoom
{
    public class ChatRoomModel
    {
        public int Id { get; init; }

        public string Name { get; init; }

        /// <summary>The owner's user name.</summary>
        public string Owner { get; init; }

        /// <summary>The owner's user id, used for authorization checks.</summary>
        public string OwnerId { get; init; }
    }
}
