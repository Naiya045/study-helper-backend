namespace StudyHelper.API.Models
{
    public class Question
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;      // MCQ, Short, Long, TrueFalse
        public string Difficulty { get; set; } = string.Empty;
        public string QuestionText { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;

        public int MaterialId { get; set; }
        public Material? Material { get; set; }   // nullable
    }
}