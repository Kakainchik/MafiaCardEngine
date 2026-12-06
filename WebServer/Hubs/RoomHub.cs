using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WebServer.Helpers;
using WebServer.Resources;
using WebServer.Services;
using WebServer.Shared;
using WebServer.Shared.Model;

namespace WebServer.Hubs
{
    [Authorize]
    public class RoomHub : Hub
    {
        private readonly IHallService hallService;
        private readonly IRoomService roomService;
        private readonly IGameHubRouteFactory routeFactory;

        public RoomHub(IHallService hallService,
            IRoomService roomService,
            IGameHubRouteFactory routeFactory)
        {
            this.hallService = hallService;
            this.roomService = roomService;
            this.routeFactory = routeFactory;

        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            long userId = this.GetCurrentUserId();

            int roomId;
            bool userPresent = roomService.TryGetRoomIdByPlayer(userId, out roomId);

            if(userPresent)
            {
                Result<long> hostIdResult = roomService.GetHostId(roomId);
                if(hostIdResult.IsSuccess && hostIdResult.Value == userId)
                {
                    await roomService.CloseRoomAsync(roomId);
                }
                else
                {
                    // Player likely was not kicked
                    roomService.KickPlayer(userId);
                    string groupName = HubHelper.MapGroupName(roomId);
                    await Clients.Group(groupName).SendAsync("RoomPlayerDisconnected", userId);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task<JoinRoomDTO> JoinRoom(int roomId)
        {
            long callerId = this.GetCurrentUserId();

            Result<GameSignature> signatureResult = await hallService.JoinRoom(callerId, roomId);

            if(!signatureResult.IsSuccess)
            {
                throw new HubException(signatureResult.Error!.Description);
            }

            UserRoomDisplayDTO? selfUser = roomService.GetUser(callerId);
            if(selfUser is null)
            {
                // Probably room has been removed
                throw new HubException(ServerErrors.JoinRoomFailed);
            }

            Result<IEnumerable<UserRoomDisplayDTO>> usersInRoomResult = roomService.GetUsers(roomId);
            if(!usersInRoomResult.IsSuccess)
            {
                // Probably room has been removed
                throw new HubException(usersInRoomResult.Error!.Description);
            }

            string groupName = HubHelper.MapGroupName(roomId);
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Notify all players in room that new player connected
            await Clients.OthersInGroup(groupName).SendAsync("RoomPlayerConnected", selfUser);

            return new JoinRoomDTO
            {
                RoomId = roomId,
                Game = signatureResult.Value!,
                HubUrl = routeFactory.GetHubUrl(signatureResult.Value),
                Users = usersInRoomResult.Value!
            };
        }

        public async Task KickPlayer(int roomId, long userId)
        {
            long callerId = this.GetCurrentUserId();
            EnsureHost(roomId, callerId);

            roomService.KickPlayer(userId);

            // Send message to all in group
            string groupName = HubHelper.MapGroupName(roomId);
            await Clients.Group(groupName).SendAsync("RoomPlayerKicked", userId);
        }

        public async Task ToggleReady(int roomId)
        {
            long callerId = this.GetCurrentUserId();
            Result<bool> readyResult = roomService.ToggleReady(callerId);

            if(!readyResult.IsSuccess)
            {
                throw new HubException(readyResult.Error!.Description);
            }

            string groupName = HubHelper.MapGroupName(roomId);
            await Clients.Group(groupName).SendAsync("RoomReadyUpdated", callerId, readyResult.Value);
        }

        public async Task CloseRoom(int roomId)
        {
            long callerId = this.GetCurrentUserId();
            EnsureHost(roomId, callerId);

            Result result = await roomService.CloseRoomAsync(roomId);
            if(!result.IsSuccess)
            {
                throw new HubException(result.Error!.Description);
            }
        }

        private void EnsureHost(int roomId, long callerId)
        {
            Result<long> hostIdResult = roomService.GetHostId(roomId);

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