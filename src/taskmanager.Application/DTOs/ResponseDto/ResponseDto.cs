namespace taskmanager.Application.DTOs.ResponseDto
{
    public class ResponseDto
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public object Data { get; set; } = default!;
        public bool IsError { get; set; }
    }
}
