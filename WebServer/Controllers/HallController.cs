using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using WebServer.Helpers;
using WebServer.Services;
using WebServer.Shared.Common.Contracts;
using WebServer.Shared.Common.Model;

namespace WebServer.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class HallController : ControllerBase
    {
        private readonly IHallService hallService;

        public HallController(IHallService hallService)
        {
            this.hallService = hallService;
        }

        /// <summary>
        /// Get a list of active open rooms by page.
        /// </summary>
        [HttpGet("{page:int?}/{onlyValid:bool?}")]
        public IActionResult Index([FromRoute] int page = 1, [FromQuery] bool onlyValid = true)
        {
            if(page < 1)
            {
                return NotFound();
            }

            IEnumerable<HallRoomDTO> rooms = hallService.GetRooms(page, onlyValid);

            return Ok(rooms);
        }

        /// <summary>
        /// Request to create a new game room.
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost("room")]
        public async Task<IActionResult> CreateNewRoom([FromBody] CreateRoomRequest request)
        {
            long userId = this.GetCurrentUserId();
            
            Result<HallRoomDTO> result = await hallService.CreateRoom(userId, request);

            if(result.IsSuccess)
            {
                string newAddress = Request.Path + $"/{result.Value!.Id}";
                return Created(newAddress, result.Value);
            }
            else
            {
                return this.MapError(result.Error);
            }
        }

        /// <summary>
        /// Get an open room by its Id.
        /// </summary>
        [HttpGet("room")]
        public IActionResult GetRoomById([FromQuery][Required] int id)
        {
            Result<HallRoomDTO> result = hallService.GetRoom(id);

            return result.IsSuccess ? Ok(result.Value) : this.MapError(result.Error);
        }
    }
}