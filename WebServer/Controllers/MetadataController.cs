using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Immutable;
using WebServer.Shared;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MetadataController : ControllerBase
    {
        private static readonly IReadOnlyDictionary<string, long> cachedGameSignature;
        private static readonly IReadOnlyDictionary<string, long> cachedGameStatus;
        private static readonly IReadOnlyDictionary<string, long> cachedChatScope;
        private static readonly IReadOnlyDictionary<string, long> cachedSubmitPlayerAction;
        private static readonly IReadOnlyDictionary<string, long> cachedGameStage;
        private static readonly IReadOnlyDictionary<string, long> cachedInfoType;
        private static readonly IReadOnlyDictionary<string, long> cachedRoleSignature;
        private static readonly IReadOnlyDictionary<string, long> cachedTeam;
        private static readonly IReadOnlyDictionary<string, long> cachedExecutorType;

        static MetadataController()
        {
            cachedGameSignature = typeof(GameSignature).GetSignature();
            cachedGameStatus = typeof(GameStatus).GetSignature();
            cachedChatScope = typeof(ChatScope).GetSignature();
            cachedSubmitPlayerAction = typeof(SubmitPlayerAction).GetSignature();
            cachedGameStage = typeof(GameStage).GetSignature();
            cachedInfoType = typeof(InfoType).GetSignature();
            cachedRoleSignature = typeof(RoleSignature).GetSignature();
            cachedTeam = typeof(Team).GetSignature();
            cachedExecutorType = typeof(ExecutorType).GetSignature();
        }

        [HttpGet("[action]")]
        public IActionResult GameSignature()
        {
            return Ok(cachedGameSignature);
        }

        [HttpGet("[action]")]
        public IActionResult GameStatus()
        {
            return Ok(cachedGameStatus);
        }

        [HttpGet("[action]")]
        public IActionResult ChatScope()
        {
            return Ok(cachedChatScope);
        }

        [HttpGet("[action]")]
        public IActionResult SubmitPlayerAction()
        {
            return Ok(cachedSubmitPlayerAction);
        }

        [HttpGet("[action]")]
        public IActionResult GameStage()
        {
            return Ok(cachedGameStage);
        }

        [HttpGet("[action]")]
        public IActionResult InfoType()
        {
            return Ok(cachedInfoType);
        }

        [HttpGet("[action]")]
        public IActionResult RoleSignature()
        {
            return Ok(cachedRoleSignature);
        }

        [HttpGet("[action]")]
        public IActionResult Team()
        {
            return Ok(cachedTeam);
        }

        [HttpGet("[action]")]
        public IActionResult ExecutorType()
        {
            return Ok(cachedExecutorType);
        }
    }
}