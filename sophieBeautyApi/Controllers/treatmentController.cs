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
    public class treatmentController : ControllerBase
    {
        private readonly ITreatmentService _treatmentService;
        private readonly ILogger<treatmentController> _logger;

        public treatmentController(ITreatmentService treatmentService, ILogger<treatmentController> logger)
        {
            this._treatmentService = treatmentService;
            this._logger = logger;
        }

        [HttpGet("AllTreatments")]
        public async Task<ActionResult> getAll()
        {
            _logger.LogInformation("ROUTE ENTERED: get all treatments.");
            var treatments = await _treatmentService.getAll();

            return Ok(treatments);
        }

        [Authorize]
        [HttpPost("Create")]
        public async Task<ActionResult> create([FromBody] treatment newTreatment)
        {
            _logger.LogInformation("ROUTE ENTERED: create treatment.");
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var treatment = await _treatmentService.create(newTreatment);
                return CreatedAtAction(nameof(create), treatment);
                
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Validation error: {Message}", ex.Message);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while creating the treatment: {ex.Message}");
                throw;
            }


        }

        [Authorize]
        [HttpPut("Update")]
        public async Task<ActionResult> update([FromBody] treatment updatedTreatment)
        {
            _logger.LogInformation("ROUTE ENTERED: update treatment.");
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (updatedTreatment.Id == null)
            {
                return NotFound();
            }

            try
            {
                bool succeeded = await _treatmentService.update(updatedTreatment);
                if (!succeeded)
                {
                    return StatusCode(500, "An internal error occurred while updating the treatment.");
                }
                return Ok();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while updating the treatment: {ex.Message}");
            }
            
        }

        [Authorize]
        [HttpDelete("Delete/{id}")]
        public async Task<ActionResult> delete(string id)
        {
            _logger.LogInformation("ROUTE ENTERED: delete treatment.");
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest("Id is required.");
            }

            bool succeeded = await _treatmentService.delete(id);

            if (!succeeded)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}