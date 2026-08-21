using Microsoft.AspNetCore.Http;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class UploadBlobDto
    {
        public IFormFile File { get; set; } = default!;
    }
}