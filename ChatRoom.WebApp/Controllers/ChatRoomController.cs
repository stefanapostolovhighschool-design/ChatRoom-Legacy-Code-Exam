using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.ChatRoom;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class ChatRoomController : Controller
    {
        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await this.chatService.ExistsAsync(id))
            {
                return this.NotFound();
            }

            string currentUserId = this.User.Id();
            if (!await this.chatService.IsMemberAsync(id, currentUserId))
            {
                return this.Unauthorized();
            }

            ChatRoomViewModel model = await this.chatService.GetChatDetailsAsync(id, currentUserId);

            return this.View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ChatRoomFormModel model = new ChatRoomFormModel();

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.SaveChatRoomAsync(model.Name, this.User.Id());

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            (ChatRoomModel room, IActionResult denied) = await this.GetOwnedRoomAsync(id);
            if (denied != null)
            {
                return denied;
            }

            return this.View(room);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(ChatRoomModel model)
        {
            (ChatRoomModel room, IActionResult denied) = await this.GetOwnedRoomAsync(model.Id);
            if (denied != null)
            {
                return denied;
            }

            await this.chatService.DeleteChatRoomAsync(room.Id);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            (ChatRoomModel room, IActionResult denied) = await this.GetOwnedRoomAsync(id);
            if (denied != null)
            {
                return denied;
            }

            ChatRoomFormModel model = new ChatRoomFormModel
            {
                Name = room.Name,
            };

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            (ChatRoomModel room, IActionResult denied) = await this.GetOwnedRoomAsync(id);
            if (denied != null)
            {
                return denied;
            }

            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.EditChatRoomAsync(id, model.Name);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            (_, IActionResult denied) = await this.GetOwnedRoomAsync(chatRoomId);
            if (denied != null)
            {
                return denied;
            }

            UserFormModel model = await this.userService.GetUsersToAddAsync(chatRoomId);

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id, nameof(this.AddUser));
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            (_, IActionResult denied) = await this.GetOwnedRoomAsync(chatRoomId);
            if (denied != null)
            {
                return denied;
            }

            UserFormModel model = await this.userService.GetUsersToRemoveAsync(chatRoomId);

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id, nameof(this.RemoveUser));
        }

        // Single place for the "room exists and the current user owns it" check.
        private async Task<(ChatRoomModel Room, IActionResult Denied)> GetOwnedRoomAsync(int chatRoomId)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(chatRoomId);
            if (room == null)
            {
                return (null, this.NotFound());
            }

            if (this.User.Id() != room.OwnerId)
            {
                return (null, this.Unauthorized());
            }

            return (room, null);
        }

        private IActionResult MembershipResponse(MembershipResult result, int chatRoomId, string listAction)
        {
            switch (result)
            {
                case MembershipResult.Success:
                    // Details shows the up-to-date member list.
                    return this.RedirectToAction(nameof(this.Details), new { id = chatRoomId });
                case MembershipResult.RoomNotFound:
                case MembershipResult.UserNotFound:
                    return this.NotFound();
                case MembershipResult.NotOwner:
                    return this.Unauthorized();
                default:
                    // AlreadyMember, NotMember, CannotRemoveOwner: nothing changed, show the fresh list.
                    this.TempData["Error"] = result switch
                    {
                        MembershipResult.AlreadyMember => "The user is already a member of this room.",
                        MembershipResult.NotMember => "The user is not a member of this room.",
                        _ => "The room owner cannot be removed.",
                    };
                    return this.RedirectToAction(listAction, new { chatRoomId });
            }
        }
    }
}
