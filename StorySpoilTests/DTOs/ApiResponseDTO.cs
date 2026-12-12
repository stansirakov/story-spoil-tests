using System.Text.Json.Serialization;

namespace StorySpoilTests.DTOs
{
    public class ApiResponseDTO
    {
        [JsonPropertyName("msg")]
        public string Msg { get; set; } = string.Empty;

        [JsonPropertyName("storyId")]
        public string? StoryId { get; set; }
    }
}
