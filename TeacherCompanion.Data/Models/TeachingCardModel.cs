using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeacherCompanion.Models
{
    public class TeachingCardModel
    {
        [Key]
        public int Id { get; set; }

        // Foreign key linking to Session
        public int SessionModelId { get; set; }

        [ForeignKey(nameof(SessionModelId))]
        public virtual SessionModel? Session { get; set; }

        // Card Identification Metadata
        public string CardTitle { get; set; } = "Card Version 1";
        public bool IsActiveCard { get; set; } = false;

        /// <summary>
        /// Stores the complete HTML content (structure, text, and CSS styles) 
        /// for this teaching card. This is what gets rendered, edited in the modal, 
        /// and compiled into PDF.
        /// </summary>
        public string HtmlContent { get; set; } = string.Empty;
    }
}