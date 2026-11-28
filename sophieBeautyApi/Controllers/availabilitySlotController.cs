using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.ServiceInterfaces;
using sophieBeautyApi.services;

namespace sophieBeautyApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class availablilitySlotController : ControllerBase
    {
        private readonly IAvailabilitySlotService _availabilitySlotService;
        private readonly ILogger<availablilitySlotController> _logger;

        public availablilitySlotController(IAvailabilitySlotService availablilitySlotService, ILogger<availablilitySlotController> logger)
        {
            _availabilitySlotService = availablilitySlotService;
            _logger = logger;
        }


        [HttpGet]
        public async Task<ActionResult<IEnumerable<availablilitySlot>>> GetAvailabilitySlots()
        {
            _logger.LogInformation("ROUTE ENTERED: GetAvailabilitySlots");
            var slots = await _availabilitySlotService.getAll();

            if (slots == null)
            {
                // This indicates a problem with the service/db call
                return StatusCode(500, new { message = "Failed to load availability slots" });
            }

            if (!slots.Any())
            {
                // No availability, but still a valid response
                return Ok(new List<availablilitySlot>());
            }

            return Ok(slots);
        }


        [Authorize]
        [HttpPost("create")]
        public async Task<ActionResult<availablilitySlot>> create([FromBody] availablilitySlot slot)
        {
            _logger.LogInformation("ROUTE ENTERED: create");
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var newSlot = await _availabilitySlotService.create(slot);


            if (newSlot == null)
            {
                return BadRequest("Overlapping availability slot");
            }

            return CreatedAtAction(nameof(create), newSlot);

        }

        [Authorize]
        [HttpDelete]
        public async Task<ActionResult<bool>> deleteAvailabilitySlot([FromBody] availablilitySlot slot)
        {
            _logger.LogInformation("ROUTE ENTERED: deleteAvailabilitySlot");
            try
            {
                var deleted = await _availabilitySlotService.delete(slot);

                if (!deleted)
                {
                    _logger.LogInformation("ROUTE ENTERED: Availability not found");
                    return NotFound(new { message = "Availability not found" });
                }

                return NoContent(); // 204 when delete succeeds
            }
            catch (FormatException)
            {
                // For example, if "id" is not a valid ObjectId for MongoDB
                return BadRequest(new { message = "Invalid ID format" });
            }
            catch (Exception ex)
            {
                // Log the error
                return StatusCode(500, new { message = "An unexpected error occurred", error = ex.Message });
            }
        }


        [HttpPost("availableTimes")]
        public async Task<ActionResult<IEnumerable<TimeSpan>>> testGetTimes([FromBody] availableTimesRequest request)
        {
            _logger.LogInformation("ROUTE ENTERED: testGetTimes");

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }


            try
            {
                var times = await _availabilitySlotService.getAvailableTimes(request);
                return Ok(times);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred", error = ex.Message });
            }
        } 
        

    }
}