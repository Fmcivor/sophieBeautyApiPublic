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


        // private readonly customerReviewService _customerReviewService;

        private readonly ILogger<customerReviewController> _logger;
        public customerReviewController(ILogger<customerReviewController> logger)
        {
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
            return Ok("Enabled reviews retrieved successfully");
        }

        [HttpDelete("deleteReview/{id}")]
        public async Task<ActionResult> deleteReview(string id)
        {
            return Ok("Review deleted successfully");
        }


    }
}