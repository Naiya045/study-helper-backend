using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyHelper.API.Data;
using StudyHelper.API.Models;
using StudyHelper.API.Services;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;

namespace StudyHelper.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MaterialController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;

        public MaterialController(AppDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
                throw new UnauthorizedAccessException("User ID not found in token");
            return userId;
        }

        [HttpPost("upload-pdf")]
        public async Task<IActionResult> UploadPdf(IFormFile file, [FromServices] PdfService pdfService)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file provided.");
            if (file.Length > 10 * 1024 * 1024) // 10 MB
                return BadRequest("File too large (max 10 MB).");

            var userId = GetUserId();

            var cacheKey = $"pdf_{file.FileName}_{file.Length}";
            if (!_cache.TryGetValue(cacheKey, out string content))
            {
                using var stream = file.OpenReadStream();
                content = pdfService.ExtractTextFromPdf(stream);
                _cache.Set(cacheKey, content, TimeSpan.FromHours(1));
            }

            var material = new Material
            {
                Title = file.FileName,
                Content = content,
                UserId = userId
            };

            _context.Materials.Add(material);
            await _context.SaveChangesAsync();
            return Ok(material);
        }

        [HttpGet]
        public async Task<IActionResult> GetMyMaterials(int page = 1, int pageSize = 10)
        {
            var userId = GetUserId();
            var query = _context.Materials.Where(m => m.UserId == userId);
            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new { total, page, pageSize, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetMaterial(int id)
        {
            var userId = GetUserId();
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (material == null) return NotFound();
            return Ok(material);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMaterial(int id, [FromBody] Material updated)
        {
            var userId = GetUserId();
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (material == null) return NotFound();

            material.Title = updated.Title;
            material.Content = updated.Content ?? material.Content;
            await _context.SaveChangesAsync();
            return Ok(material);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMaterial(int id)
        {
            var userId = GetUserId();
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (material == null) return NotFound();

            _context.Materials.Remove(material);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}