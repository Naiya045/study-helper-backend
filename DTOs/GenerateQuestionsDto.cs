namespace StudyHelper.API.DTOs
{
    public class GenerateQuestionsDto
    {
        public int ShortCount { get; set; } = 3;
        public int McqCount { get; set; } = 3;
        public int LongCount { get; set; } = 1;
        public int TrueFalseCount { get; set; } = 2;
        public string Difficulty { get; set; } = "Mixed";
    }
}