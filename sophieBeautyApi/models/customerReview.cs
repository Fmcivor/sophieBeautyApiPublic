using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace sophieBeautyApi.Models
{

    public class CustomerReview
    {

        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? id { get; set; }

        [Required]
        [RegularExpression(@"^[A-Za-z]+(?: [A-Za-z]+)*$")]
        [MinLength(2, ErrorMessage = "Customer name must be at least 2 characters long.")]
        [MaxLength(50, ErrorMessage = "Customer name cannot exceed 50 characters.")]
        public string customerName { get; set; }

        [Required]
        [MinLength(20, ErrorMessage = "Review text must be at least 20 characters long.")]
        [MaxLength(500, ErrorMessage = "Review text cannot exceed 500 characters.")]
        public string reviewText { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int rating { get; set; }

        [Required]
        public bool isEnabled { get; set; } = false;



        public CustomerReview(string customerName, string reviewText, int rating)
        {
            this.customerName = customerName;
            this.reviewText = reviewText;
            this.rating = rating;
        }

    }

}