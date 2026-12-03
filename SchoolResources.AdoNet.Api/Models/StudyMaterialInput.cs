using System.ComponentModel.DataAnnotations;

namespace SchoolResources.AdoNet.Api.Models
{
    public class StudyMaterialInput
    {
        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string Subject { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Description { get; set; } = string.Empty;
    }
}
