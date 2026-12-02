using GameLogic.ParanoiaCorp.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebServer.Filters;
using WebServer.Helpers;
using WebServer.Resources;
using WebServer.Services;
using WebServer.Services.ParanoiaCorp;
using WebServer.Shared.Common.Model;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Extensions;
using WebServer.Shared.ParanoiaCorp.Model;
using WebServer.Shared.ParanoiaCorp.Resources;
using ExecutorAttribute = GameLogic.Attributes.ExecutorAttribute;

namespace WebServer.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ParanoiaController : ControllerBase
    {
        private static readonly IReadOnlyDictionary<string, long> cachedPlayerActionSignature;

        private readonly IRoomService roomService;
        private readonly IParanoiaService sessionService;

        static ParanoiaController()
        {
            cachedPlayerActionSignature = typeof(SubmitPlayerAction).GetSignature();
        }

        public ParanoiaController(IRoomService roomService,
            IParanoiaService sessionService)
        {
            this.roomService = roomService;
            this.sessionService = sessionService;
        }

        [AllowAnonymous]
        [HttpGet("signature/player-action")]
        public IActionResult GetPlayerActionSignature()
        {
            return Ok(cachedPlayerActionSignature);
        }

        [AllowAnonymous]
        [HttpGet("role-metadata")]
        public IActionResult GetRoleMetadata([FromBody] RoleSignature role)
        {
            ExecutorAttribute executorAttr = role.GetExecutorAttribute();
            ChatScopeAttribute[] scopeAttrs = role.GetChatScopes();
            ChatScopeDTO[] scopeDtos = new ChatScopeDTO[scopeAttrs.Length];

            for(int i = 0; i < scopeAttrs.Length; i++)
            {
                ChatScopeDTO scopeDto = new ChatScopeDTO
                {
                    ChatScope = scopeAttrs[i].Scope,
                    IsReadOnly = !scopeAttrs[i].CanWrite
                };
                scopeDtos[i] = scopeDto;
            }

            RoleMetadataDTO dto = new RoleMetadataDTO
            {
                Team = role.GetTeam(),
                ExecutorType = executorAttr.EType,
                ChatScopes = scopeDtos
            };
            return Ok(dto);
        }

        [AllowAnonymous]
        [HttpGet("role")]
        public IActionResult GetRoleDisplayData([FromBody] RoleSignature role)
        {
            RoleDisplayDataDTO dto = new RoleDisplayDataDTO
            {
                Signature = role,
                IsUnique = role.IsUnique(),
                Name = role.GetLocalizedName(),
                Faction = role.GetLocilizedBelonging(),
                Description = role.GetLocilizedDescription(),
                Ability = role.GetLocilizedAbility()
            };
            return Ok(dto);
        }

        [AllowAnonymous]
        [HttpGet("roles")]
        public IActionResult GetRoleDirectory()
        {
            IEnumerable<RoleDisplayDataDTO> allRoles = Enum.GetValues<RoleSignature>().
                    Select(r =>
                    {
                        RoleDisplayDataDTO item = new RoleDisplayDataDTO
                        {
                            Signature = r,
                            IsUnique = r.IsUnique(),
                            Name = r.GetLocalizedName(),
                            Faction = r.GetLocilizedBelonging(),
                            Description = r.GetLocilizedDescription(),
                            Ability = r.GetLocilizedAbility()
                        };
                        return item;
                    });
            return Ok(allRoles);
        }

        [HttpGet("room/{roomId:int}")]
        public IActionResult GetLobbySettings([FromRoute] int roomId)
        {
            Result<LobbySettings> dtoResult = sessionService.GetLobbySettings(roomId);
            return dtoResult.IsSuccess ? Ok(dtoResult.Value!) : this.MapError(dtoResult.Error);
        }

        [HttpPost("room/{roomId:int}/close")]
        public async Task<IActionResult> CloseRoom([FromRoute] int roomId)
        {
            long userId = this.GetCurrentUserId();
            
            Result<long> hostIdResult = roomService.GetHostId(roomId);
            if(!hostIdResult.IsSuccess)
            {
                return this.MapError(hostIdResult.Error);
            }

            if(userId != hostIdResult.Value!)
            {
                return Forbid(ServerErrors.HostAccessOnly);
            }

            Result result = await roomService.CloseRoomAsync(roomId);
            return result.IsSuccess ? Ok() : this.MapError(result.Error);
        }

        [HttpPost("room/{roomId:int}/start")]
        public async Task<IActionResult> StartGame([FromRoute] int roomId)
        {
            long userId = this.GetCurrentUserId();
            Result<long> hostIdResult = roomService.GetHostId(roomId);
            if(!hostIdResult.IsSuccess)
            {
                return this.MapError(hostIdResult.Error);
            }

            if(userId != hostIdResult.Value!)
            {
                return Forbid(ServerErrors.HostAccessOnly);
            }

            Result<AggregateValidationDTO> dtoResult = await sessionService.StartSessionAsync(roomId);
            if(!dtoResult.IsSuccess)
            {
                this.MapError(dtoResult.Error);
            }

            if(!dtoResult.Value!.IsValid)
            {
                return BadRequest(dtoResult.Value!.Errors);
            }
            else
            {
                return Ok();
            }
        }

        [HttpGet("room/{roomId:int}/game-state")]
        public IActionResult GetGameState([FromRoute] int roomId)
        {
            Result<GameStateDTO> result = sessionService.GetGameState(roomId);
            return result.IsSuccess ? Ok(result) : this.MapError(result.Error);
        }

        [HttpGet("room/{roomId:int}/self-state")]
        public IActionResult GetPlayerSelfState([FromRoute] int roomId)
        {
            long userId = this.GetCurrentUserId();
            Result<PlayerSelfStateDTO> result = sessionService.GetPlayerSelfState(userId, roomId);
            return result.IsSuccess ? Ok(result) : this.MapError(result.Error);
        }

        [HttpPost("room/{roomId:int}/action")]
        [UseGameContext]
        public async Task<IActionResult> SubmitAction([FromBody] PlayerActionRequest req)
        {
            Result result = await sessionService.SubmitActionAsync(req);
            return result.IsSuccess ? Ok(result) : this.MapError(result.Error);
        }

        [HttpPost("room/{roomId:int}/chat")]
        public async Task<IActionResult> SendChat([FromRoute] int roomId, [FromBody] SendChatMessageRequest req)
        {
            long userId = this.GetCurrentUserId();
            Result result = await sessionService.SendChatMessageAsync(userId, roomId, req.Scope, req.Message);
            return result.IsSuccess ? Ok(result) : this.MapError(result.Error);
        }
    }
}