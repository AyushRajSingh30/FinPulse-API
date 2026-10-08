using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class CreateNotepadNoteDto
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        public string Title { get; set; } = "Untitled.txt";

        [MaxLength(2000000, ErrorMessage = "Content cannot exceed 2MB.")]
        public string Content { get; set; } = string.Empty;

        [Range(0, 1000, ErrorMessage = "Order must be between 0 and 1000.")]
        public int Order { get; set; } = 0;
    }

    public class UpdateNotepadNoteDto
    {
        [StringLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        public string? Title { get; set; }

        [MaxLength(2000000, ErrorMessage = "Content cannot exceed 2MB.")]
        public string? Content { get; set; }

        [Range(0, 1000, ErrorMessage = "Order must be between 0 and 1000.")]
        public int? Order { get; set; }
    }

    public class ReorderNotepadNotesDto
    {
        public List<ReorderNotepadItemDto> Items { get; set; } = new();
    }

    public class ReorderNotepadItemDto
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Range(0, 1000)]
        public int Order { get; set; }
    }
}
