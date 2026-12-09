using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.services;

namespace sophieBeautyApi.Controllers
{

    [ApiController]
    [Route("[controller]")]
    public class customerReviewController : ControllerBase
    {


        private readonly customerReviewService _customerReviewService;

        private readonly ILogger<customerReviewController> _logger;
        public customerReviewController(customerReviewService customerReviewService, ILogger<customerReviewController> logger)
        {
            _customerReviewService = customerReviewService;
            _logger = logger;
        }


        [HttpPost("submitReview")]
        public async Task<ActionResult> submitReview(CustomerReview review)
        {

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            return CreatedAtAction("getReviews", new { id = review.id });

        }

        [Authorize]
        [HttpPut("updateReviewStatus/{id}")]
        public async Task<ActionResult> updateReviewStatus(string id, bool isEnabled)
        {
            return Ok("Review status updated successfully");
        }

        [Authorize]
        [HttpGet("getAllReviews")]
        public async Task<ActionResult> getReviews()
        {
            return Ok("Reviews retrieved successfully");
        }

        [HttpGet("getEnabledReviews")]
        public async Task<ActionResult> getEnabledReviews()
        {
            _logger.LogInformation("Fetching enabled reviews");

            try
            {
                var enabledReviews = await _customerReviewService.getEnabled();

                if (enabledReviews == null || !enabledReviews.Any())
                {
                    _logger.LogWarning("No enabled reviews found");
                    return NotFound("No enabled reviews found.");
                }


                _logger.LogInformation("Successfully fetched {Count} enabled reviews", enabledReviews.Count());
                return Ok(enabledReviews);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching enabled reviews");
                return StatusCode(500, "An error occurred while fetching the reviews.");
            }
        }

        [HttpDelete("deleteReview/{id}")]
        public async Task<ActionResult> deleteReview(string id)
        {

            try
            {
                _logger.LogInformation("Attempting to delete review with ID: {ReviewId}", id);
                var result = await _customerReviewService.deleteById(id);
                if (result)
                {
                    _logger.LogInformation("Successfully deleted review with ID: {ReviewId}", id);
                    return NoContent();
                }
                else
                {
                    _logger.LogWarning("No review found with ID: {ReviewId}", id);
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting review with ID: {ReviewId}", id);
                return StatusCode(500, "An error occurred while deleting the review.");
            }
        }


    }
}