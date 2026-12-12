using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.services;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.Controllers
{

    [ApiController]
    [Route("[controller]")]
    public class customerReviewController : ControllerBase
    {


        private readonly ICustomerReviewServiceInterface _customerReviewService;

        private readonly ILogger<customerReviewController> _logger;
        public customerReviewController(ICustomerReviewServiceInterface customerReviewService, ILogger<customerReviewController> logger)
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

            try
            {
                var createdReview = await _customerReviewService.create(review);
                return CreatedAtAction("getReviews", new { id = createdReview.id }, createdReview);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating review");
                return StatusCode(500, "An error occurred while creating the review.");
            }

        }

        [Authorize]
        [HttpPut("updateReviewStatus/{id}/{isEnabled}")]
        public async Task<ActionResult> updateReviewStatus(string id, bool isEnabled)
        {
            try
            {
                var updatedReview = await _customerReviewService.updateStatus(id, isEnabled);
                if (updatedReview == null)
                {
                    _logger.LogWarning("No review found with ID: {ReviewId}", id);
                    return NotFound();
                }
                return Ok(updatedReview);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating review status for ID: {ReviewId}", id);
                return StatusCode(500, "An error occurred while updating the review status.");
            }
        }

        [Authorize]
        [HttpGet("getAllReviews")]
        public async Task<ActionResult> getReviews()
        {
            _logger.LogInformation("Fetching all reviews");

            try
            {
                var reviews = await _customerReviewService.getAll();

                if (reviews == null || !reviews.Any())
                {
                    _logger.LogWarning("No reviews found");
                    return NotFound("No reviews found.");
                }

                _logger.LogInformation("Successfully fetched {Count} reviews", reviews.Count());
                return Ok(reviews);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching reviews");
                return StatusCode(500, "An error occurred while fetching the reviews.");
            }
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
                    return NoContent(); // Return NoContent even if the review was not found, as per your original logic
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