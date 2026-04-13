using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyHelper.API.Data;
using StudyHelper.API.Models;
using StudyHelper.API.Services;
using StudyHelper.API.DTOs;
using System.Security.Claims;
using Hangfire;

namespace StudyHelper.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class QuestionController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IBackgroundJobClient _backgroundJobs;

        public QuestionController(AppDbContext context, IBackgroundJobClient backgroundJobs)
        {
            _context = context;
            _backgroundJobs = backgroundJobs;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
                throw new UnauthorizedAccessException("User ID not found in token");
            return userId;
        }

        [HttpGet("material/{materialId}")]
        public async Task<IActionResult> GetQuestions(int materialId, [FromQuery] QuestionFilterDto filter)
        {
            var userId = GetUserId();
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == materialId && m.UserId == userId);
            if (material == null) return NotFound();

            var query = _context.Questions.Where(q => q.MaterialId == materialId);

            if (!string.IsNullOrEmpty(filter.Type))
                query = query.Where(q => q.Type == filter.Type);
            if (!string.IsNullOrEmpty(filter.Difficulty))
                query = query.Where(q => q.Difficulty == filter.Difficulty);
            if (!string.IsNullOrEmpty(filter.Search))
                query = query.Where(q => q.QuestionText.Contains(filter.Search));

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(q => q.Type)
                .ThenBy(q => q.Difficulty)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var result = new PaginatedResult<Question>
            {
                Items = items,
                TotalCount = total,
                Page = filter.Page,
                PageSize = filter.PageSize
            };
            return Ok(result);
        }

        [HttpPost("generate-ai-save/{materialId}")]
        public async Task<IActionResult> GenerateAndSave(int materialId, [FromBody] GenerateQuestionsDto? options)
        {
            var userId = GetUserId();
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == materialId && m.UserId == userId);
            if (material == null) return NotFound();

            var jobId = _backgroundJobs.Enqueue<BackgroundQuestionGenerator>(x =>
                x.GenerateAsync(materialId, material.Content, options ?? new GenerateQuestionsDto(), CancellationToken.None));

            return Accepted(new { jobId, message = "Question generation started. Use /hangfire to monitor." });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateQuestion(int id, [FromBody] Question updated)
        {
            var userId = GetUserId();
            var question = await _context.Questions
                .Include(q => q.Material)
                .FirstOrDefaultAsync(q => q.Id == id && q.Material!.UserId == userId);
            if (question == null) return NotFound();

            question.QuestionText = updated.QuestionText;
            question.Answer = updated.Answer;
            question.Difficulty = updated.Difficulty;
            question.Type = updated.Type;
            await _context.SaveChangesAsync();
            return Ok(question);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteQuestion(int id)
        {
            var userId = GetUserId();
            var question = await _context.Questions
                .Include(q => q.Material)
                .FirstOrDefaultAsync(q => q.Id == id && q.Material!.UserId == userId);
            if (question == null) return NotFound();

            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}