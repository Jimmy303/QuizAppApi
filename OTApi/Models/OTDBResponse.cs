using System.Text.Json.Serialization;

namespace OTApi.Models
{
    public class OTDBResponse
    {
        [JsonPropertyName("response_code")]
        public int ResponseCode { get; set; }
        public List<RawQuestionModel> Results { get; set; } = [];
    }
}
