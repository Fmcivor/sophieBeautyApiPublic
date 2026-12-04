using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System.Diagnostics.CodeAnalysis;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace sophieBeautyApi.Models
{
    public class treatment
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Id { get; set; }

        [Required]
        public string name { get; set; }

        [Required]
        [Range(0, 500, ErrorMessage = "Price must be between 0 and 10000.")]
        public int price { get; set; }

        [Required]
        [Range(0, 180, ErrorMessage = "Duration must be between 0 and 180 minutes.")]
        [JsonPropertyName("duration")]
        public int duration { get; set; }

        [Required]
        public string type { get; set; }

        [Required]
        [MinLength(20)]
        [MaxLength(150)]
        public string description { get; set; }

    }
}
