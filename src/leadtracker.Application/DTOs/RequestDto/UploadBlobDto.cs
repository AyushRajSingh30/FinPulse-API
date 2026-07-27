using Microsoft.AspNetCore.Http;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class UploadBlobDto
    {
        public IFormFile File { get; set; } = default!;
    }
}