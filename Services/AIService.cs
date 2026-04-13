using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StudyHelper.API.DTOs;
using System.Text;
using System.Text.RegularExpressions;

namespace StudyHelper.API.Services
{
    public class AIService
    {
        private readonly IConfiguration _config;

        public AIService(IConfiguration config)
        {
            _config = config;
        }

        private static string ExtractJson(string rawResponse)
        {
            var jsonBlockMatch = Regex.Match(rawResponse, @"```json\s*(\{.*?\})\s*```", RegexOptions.Singleline);
            if (jsonBlockMatch.Success)
                return jsonBlockMatch.Groups[1].Value;

            var backtickMatch = Regex.Match(rawResponse, @"`(\{.*?\})`", RegexOptions.Singleline);
            if (backtickMatch.Success)
                return backtickMatch.Groups[1].Value;

            int start = rawResponse.IndexOf('{');
            int end = rawResponse.LastIndexOf('}');
            if (start != -1 && end != -1 && end > start)
                return rawResponse.Substring(start, end - start + 1);

            return rawResponse;
        }

        // Original method (kept for compatibility, but background generator uses the new one)
        public async Task<dynamic?> GenerateStructuredQuestions(string content)
        {
            return await GenerateStructuredQuestions(content, new GenerateQuestionsDto());
        }

        // New method that accepts options
        public async Task<dynamic?> GenerateStructuredQuestions(string content, GenerateQuestionsDto options)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentNullException(nameof(content));

            var apiKey = _config["OpenAI:ApiKey"] ?? throw new Exception("API Key missing");
            var url = _config["OpenAI:BaseUrl"] ?? throw new Exception("BaseUrl missing");
            var model = _config["OpenAI:Model"] ?? "openai/gpt-3.5-turbo";

            if (content.Length > 3000)
                content = content.Substring(0, 3000);

            var prompt = $@"
Generate exam questions in STRICT JSON format. DO NOT include any other text.
Desired difficulty: {options.Difficulty}. 
Approximate counts: Short={options.ShortCount}, MCQ={options.McqCount}, Long={options.LongCount}, TrueFalse={options.TrueFalseCount}.

The JSON must have this exact structure:
{{
  ""ShortQuestions"": [{{""question"": ""..."", ""difficulty"": ""Easy/Medium/Hard""}}],
  ""MCQs"": [{{""question"": ""..."", ""options"": [""A"", ""B"", ""C"", ""D""], ""answer"": ""A"", ""difficulty"": ""Easy/Medium/Hard""}}],
  ""LongQuestions"": [{{""question"": ""..."", ""difficulty"": ""Easy/Medium/Hard""}}],
  ""TrueFalse"": [{{""question"": ""..."", ""answer"": true/false, ""difficulty"": ""Easy/Medium/Hard""}}]
}}

Syllabus: {content}
";

            var requestBody = new
            {
                model = model,
                messages = new[] { new { role = "user", content = prompt } }
            };

            using var http = new HttpClient();
            http.DefaultRequestHeaders.Clear();
            http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            http.DefaultRequestHeaders.Add("HTTP-Referer", "http://localhost");
            http.DefaultRequestHeaders.Add("X-Title", "StudyHelper");

            var response = await http.PostAsync(url,
                new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json"));
            var result = await response.Content.ReadAsStringAsync();

            JObject? parsed = null;
            try { parsed = JsonConvert.DeserializeObject<JObject>(result); }
            catch (JsonException ex) { throw new Exception("Invalid AI response", ex); }

            if (parsed == null) throw new Exception("AI response null");

            var choices = parsed["choices"] as JArray;
            if (choices == null || choices.Count == 0) throw new Exception("No AI choices");

            var contentToken = choices[0]?["message"]?["content"];
            if (contentToken == null) throw new Exception("AI content missing");

            var rawJson = contentToken.ToString();
            if (string.IsNullOrWhiteSpace(rawJson)) throw new Exception("AI content empty");

            var cleanJson = ExtractJson(rawJson);
            try
            {
                return JsonConvert.DeserializeObject<dynamic>(cleanJson);
            }
            catch (JsonException ex)
            {
                throw new Exception($"JSON parse error. Cleaned JSON: {cleanJson}", ex);
            }
        }
    }
}