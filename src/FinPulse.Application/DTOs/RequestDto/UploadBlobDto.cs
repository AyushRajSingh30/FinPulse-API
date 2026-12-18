using Microsoft.AspNetCore.Http;

namespace FinPulse.Application.DTOs.RequestDto
{
    public class UploadBlobDto
    {
        public IFormFile File { get; set; } = default!;
    }
}