using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using WebServer.Model.ParanoiaCorp;
using WebServer.Model.Room;
using WebServer.Model.User;
using WebServer.Services;
using WebServer.Resources;
using WebServer.Shared.HubObjects;
using ParanoiaRoleSignature = WebServer.Shared.ParanoiaCorp.GameObjects.RoleSignature;

namespace WebServer.Hubs
{
    [Authorize]
    public class LobbyHub : Hub
    {
        private readonly IHallService hallService;
        private readonly IWaitRoomRepository roomRepository;
        private readonly IParanoiaGameRepository paranoiaGameRepository;
        private readonly IServiceProvider serviceProvider;

        public LobbyHub(IHallService hallService,
            IWaitRoomRepository roomRepository,
            IParanoiaGameRepository paranoiaGameRepository,
            IServiceProvider serviceProvider)
        {
            this.hallService = hallService;
            this.roomRepository = roomRepository;
            this.paranoiaGameRepository = paranoiaGameRepository;
            this.serviceProvider = serviceProvider;
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            hallService.KickPlayer(UnboxClaims());
            await base.OnDisconnectedAsync(exception);
        }

        private bool IsRoomHost(int roomId, UserDTO user)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            return room != null && room.Host.Id == user.Id;
        }

        public async Task<string> JoinParanoiaRoom(int roomId)
        {
            UserDTO user = UnboxClaims();
            if(roomRepository.GetRoom(roomId) == null)
            {
                throw new HubException(ParanoiaMessages.GetCurrent("HubRoomClosed"));
            }
            string groupName = LobbyHubConstants.MapGroupName(roomId);
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Join lobby in room repository if not already in
            hallService.JoinRoom(roomId, user, out _);

            // Notify all players in lobby that room was updated
            await Clients.Group(groupName).SendAsync("ParanoiaRoomUpdated", roomId);

            // If game is active, notify state changed
            if(paranoiaGameRepository.HasGame(roomId))
            {
                await Clients.Caller.SendAsync("ParanoiaStateChanged", roomId);
            }

            return groupName;
        }

        public async Task LeaveParanoiaRoom(int roomId)
        {
            UserDTO user = UnboxClaims();
            string groupName = LobbyHubConstants.MapGroupName(roomId);

            if(paranoiaGameRepository.HasGame(roomId))
            {
                // Leaving mid-game would block everybody's confirmations; the host ends the game instead.
                throw new HubException(ParanoiaMessages.GetCurrent("HubGameInProgress"));
            }

            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room != null && room.Host.Id == user.Id)
            {
                // The host leaving a lobby closes the room for everyone
                var lobbyService = serviceProvider.GetRequiredService<IParanoiaLobbyService>();
                await lobbyService.CloseRoomAsync(roomId, user.Id);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
                return;
            }

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            hallService.KickPlayer(user);
            await Clients.Group(groupName).SendAsync("ParanoiaRoomUpdated", roomId);
        }

        public async Task ToggleParanoiaReady(int roomId)
        {
            UserDTO user = UnboxClaims();
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room != null && room.Players.TryGetValue(user.Id, out var player))
            {
                roomRepository.SetReadiness(roomId, user.Id, !player.IsReady);
                string groupName = LobbyHubConstants.MapGroupName(roomId);
                await Clients.Group(groupName).SendAsync("ParanoiaRoomUpdated", roomId);
            }
        }

        public async Task UpdateParanoiaRole(int roomId, string role, int count)
        {
            if(!IsRoomHost(roomId, UnboxClaims()))
            {
                throw new HubException(ParanoiaMessages.GetCurrent("HubHostConfigureRolesOnly"));
            }
            if(Enum.TryParse<ParanoiaRoleSignature>(role, true, out var roleSig))
            {
                roomRepository.SetParanoiaRole(roomId, roleSig, count);
                string groupName = LobbyHubConstants.MapGroupName(roomId);
                await Clients.Group(groupName).SendAsync("ParanoiaRoomUpdated", roomId);
            }
        }

        public async Task ClearParanoiaRoles(int roomId)
        {
            if(!IsRoomHost(roomId, UnboxClaims()))
            {
                throw new HubException(ParanoiaMessages.GetCurrent("HubHostConfigureRolesOnly"));
            }
            roomRepository.ClearParanoiaRoles(roomId);
            string groupName = LobbyHubConstants.MapGroupName(roomId);
            await Clients.Group(groupName).SendAsync("ParanoiaRoomUpdated", roomId);
        }

        public async Task StartParanoiaGame(int roomId)
        {
            UserDTO user = UnboxClaims();
            var paranoiaLobbyService = serviceProvider.GetRequiredService<IParanoiaLobbyService>();
            await paranoiaLobbyService.StartGameAsync(roomId, user.Id);
        }

        public async Task SubmitIntroReady(int roomId)
        {
            UserDTO user = UnboxClaims();
            ParanoiaGameSession? session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleIntroReadyAsync(user.Id);
            }
        }

        public async Task SubmitOvertimeAction(int roomId, ulong[] targets, bool isSkip)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleOvertimeActionAsync(user.Id, targets, isSkip);
            }
        }

        public async Task SubmitOvertimeReady(int roomId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleOvertimeReadyAsync(user.Id);
            }
        }

        public async Task SubmitDirectorStartBoard(int roomId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleDirectorStartBoardAsync(user.Id);
            }
        }

        public async Task SubmitDirectorSelectCandidate(int roomId, ulong candidateId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleDirectorSelectCandidateAsync(user.Id, candidateId);
            }
        }

        public async Task SubmitDirectorUseVeto(int roomId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleDirectorUseVetoAsync(user.Id);
            }
        }

        public async Task SubmitDirectorFire(int roomId, ulong candidateId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleDirectorFireAsync(user.Id, candidateId);
            }
        }

        public async Task SubmitDirectorSkip(int roomId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleDirectorSkipAsync(user.Id);
            }
        }

        public async Task SubmitEveningFinish(int roomId)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.HandleEveningFinishAsync(user.Id);
            }
        }

        public async Task SendParanoiaChat(int roomId, string scope, string message)
        {
            UserDTO user = UnboxClaims();
            var session = paranoiaGameRepository.GetGame(roomId);
            if(session != null)
            {
                await session.SendChatMessageAsync(user.Id, scope, message);
            }
        }

        private UserDTO UnboxClaims()
        {
            ulong userId = ulong.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
            string username = Context.User!.FindFirstValue(ClaimTypes.Name)!;
            return new UserDTO(userId, username);
        }
    }
}
