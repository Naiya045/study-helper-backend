using StudyHelper.API.Models;

namespace StudyHelper.API.Services
{
    public class QuestionService
    {
        public List<Question> GenerateQuestions(string content, int materialId)
        {
            var questions = new List<Question>();

            questions.Add(new Question
            {
                Type = "Short",
                Difficulty = "Easy",
                QuestionText = "What is main concept?",
                Answer = "Generated Answer",
                MaterialId = materialId
            });

            questions.Add(new Question
            {
                Type = "MCQ",
                Difficulty = "Medium",
                QuestionText = "Choose correct option?",
                Answer = "Option A",
                MaterialId = materialId
            });

            return questions;
        }
    }
}