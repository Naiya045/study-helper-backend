using StudyHelper.API.Data;
using StudyHelper.API.Models;
using StudyHelper.API.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace StudyHelper.API.Services
{
    public class BackgroundQuestionGenerator
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<BackgroundQuestionGenerator> _logger;

        public BackgroundQuestionGenerator(IServiceProvider services, ILogger<BackgroundQuestionGenerator> logger)
        {
            _services = services;
            _logger = logger;
        }

        public async Task GenerateAsync(int materialId, string content, GenerateQuestionsDto options, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting question generation for material {MaterialId}", materialId);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var aiService = scope.ServiceProvider.GetRequiredService<AIService>();

            var aiData = await aiService.GenerateStructuredQuestions(content, options);
            if (aiData == null)
            {
                _logger.LogError("AI failed for material {MaterialId}", materialId);
                return;
            }

            var questionsToAdd = new List<Question>();

            // Process each type with optional count limits
            if (aiData.ShortQuestions != null)
            {
                int count = 0;
                foreach (var sq in aiData.ShortQuestions)
                {
                    if (options.ShortCount > 0 && count++ >= options.ShortCount) break;
                    questionsToAdd.Add(new Question
                    {
                        Type = "Short",
                        Difficulty = sq.difficulty?.ToString() ?? "Medium",
                        QuestionText = sq.question.ToString(),
                        Answer = "",
                        MaterialId = materialId
                    });
                }
            }

            // Similar for MCQs, LongQuestions, TrueFalse
            if (aiData.MCQs != null)
            {
                int count = 0;
                foreach (var mcq in aiData.MCQs)
                {
                    if (options.McqCount > 0 && count++ >= options.McqCount) break;
                    questionsToAdd.Add(new Question
                    {
                        Type = "MCQ",
                        Difficulty = mcq.difficulty?.ToString() ?? "Medium",
                        QuestionText = mcq.question.ToString(),
                        Answer = mcq.answer.ToString(),
                        MaterialId = materialId
                    });
                }
            }

            if (aiData.LongQuestions != null)
            {
                int count = 0;
                foreach (var lq in aiData.LongQuestions)
                {
                    if (options.LongCount > 0 && count++ >= options.LongCount) break;
                    questionsToAdd.Add(new Question
                    {
                        Type = "Long",
                        Difficulty = lq.difficulty?.ToString() ?? "Hard",
                        QuestionText = lq.question.ToString(),
                        Answer = "",
                        MaterialId = materialId
                    });
                }
            }

            if (aiData.TrueFalse != null)
            {
                int count = 0;
                foreach (var tf in aiData.TrueFalse)
                {
                    if (options.TrueFalseCount > 0 && count++ >= options.TrueFalseCount) break;
                    questionsToAdd.Add(new Question
                    {
                        Type = "TrueFalse",
                        Difficulty = tf.difficulty?.ToString() ?? "Easy",
                        QuestionText = tf.question.ToString(),
                        Answer = tf.answer.ToString(),
                        MaterialId = materialId
                    });
                }
            }

            await db.Questions.AddRangeAsync(questionsToAdd, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Added {Count} questions for material {MaterialId}", questionsToAdd.Count, materialId);
        }
    }
}