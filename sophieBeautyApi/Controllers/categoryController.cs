using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.Controllers
{

    [ApiController]
    [Route("[controller]")]
    public class categoryController : ControllerBase
    {
        private ICategoryService _categoryService;
        private ILogger<categoryController> _logger;

        public categoryController(ICategoryService categoryService, ILogger<categoryController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }



        [HttpGet]
        public async Task<ActionResult> all()
        {
            _logger.LogInformation("ROUTE ENTERED: all categories");
            var categories = await _categoryService.getAll();

            return Ok(categories);
        }


        [Authorize]
        [HttpPost]
        public async Task<ActionResult> create([FromBody] category c)
        {
            _logger.LogInformation("ROUTE ENTERED: create category");

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid request body", ModelState);
                return BadRequest(ModelState);
            }

            var category = await _categoryService.create(c.name);
            if (category == null)
            {
                return Conflict("Category already exists");
            }



            Response.Headers.Append("Category-created-successfully", category.Id);
            return StatusCode(201, category);

        }


        [Authorize]
        [HttpDelete]
        public async Task<ActionResult> delete([FromBody] string categoryId)
        {

            bool deleted = await _categoryService.delete(categoryId);

            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}