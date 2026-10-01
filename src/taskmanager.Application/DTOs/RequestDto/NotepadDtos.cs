namespace taskmanager.Application.DTOs.RequestDto
{
    public class CreateNotepadNoteDto
    {
        public string Title { get; set; } = "Untitled.txt";
        public string Content { get; set; } = string.Empty;
        public int Order { get; set; } = 0;
    }

    public class UpdateNotepadNoteDto
    {
        public string? Title { get; set; }
        public string? Content { get; set; }
        public int? Order { get; set; }
    }
}
