namespace leadtracker.Api.Model.ResponseDto
{
    public class ListResponseDto
    {
        public IEnumerable<object> Items { get; set; }
        public long TotalCount { get; set; }
        public int TotalPages { get; set; }

    }
}
