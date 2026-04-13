namespace StudyHelper.API.DTOs
{
    public class QuestionFilterDto
    {
        public string? Type { get; set; }       // Short, MCQ, Long, TrueFalse
        public string? Difficulty { get; set; } // Easy, Medium, Hard
        public string? Search { get; set; }     // search in QuestionText
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}