using GameLogic.ParanoiaCorp.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;
using WebServer.Helpers;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Resources;
using WebServer.Services;
using WebServer.Services.ParanoiaCorp;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Hubs
{
    [Authorize]
    public class ParanoiaHub : Hub
    {
        private readonly IRoomService roomService;
        private readonly IParanoiaService sessionService;

        public ParanoiaHub(IRoomService roomService,
            IParanoiaService sessionService)
        {
            this.roomService = roomService;
            this.sessionService = sessionService;
        }

        public override async Task OnConnectedAsync()
        {
            long callerId = this.GetCurrentUserId();

            int roomId;
            if(roomService.TryGetRoomIdByPlayer(callerId, out roomId))
            {
                string groupName = HubHelper.MapGroupName(roomId);
                await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
                await base.OnConnectedAsync();
            }
            else
            {
                Context.Abort();
            }
        }

        public async Task UpdateRole(int roomId, RoleSignature role, [MinLength(1)] int count)
        {
            long callerId = this.GetCurrentUserId();
            EnsureHost(roomId, callerId);

            Result<LobbySettings> roleResult = sessionService.SetRole(roomId, role, count);
            if(!roleResult.IsSuccess)
            {
                throw new HubException(roleResult.Error!.Description);
            }

            // Don't bother the host by resending back settings
            string groupName = HubHelper.MapGroupName(roomId);
            await Clients.OthersInGroup(groupName).SendAsync("ParanoiaSettingsUpdated", roleResult.Value!);
        }

        public async Task ClearRoles(int roomId)
        {
            long callerId = this.GetCurrentUserId();
            EnsureHost(roomId, callerId);

            Result<LobbySettings> roleResult = sessionService.ClearRoles(roomId);
            if(!roleResult.IsSuccess)
            {
                throw new HubException(roleResult.Error!.Description);
            }

            // Don't bother the host by resending back settings
            string groupName = HubHelper.MapGroupName(roomId);
            await Clients.OthersInGroup(groupName).SendAsync("ParanoiaSettingsUpdated", roleResult.Value!);
        }

        public async Task SendChat(int sessionId, ChatScope scope, string message)
        {
            long callerId = this.GetCurrentUserId();
            Result result = await sessionService.SendChatMessageAsync(callerId, sessionId, scope, message);

            if(!result.IsSuccess)
            {
                throw new HubException(result.Error!.Description);
            }
        }

        private void EnsureHost(int roomId, long callerId)
        {
            Result<long> hostIdResult = sessionService.GetHostId(roomId);

            if(!hostIdResult.IsSuccess)
            {
                throw new HubException(hostIdResult.Error!.Description);
            }

            if(callerId != hostIdResult.Value)
            {
                throw new HubException(ServerErrors.HostAccessOnly);
            }
        }
    }
}