namespace MsisdnSearchApi.DTOs;

public class BulkSearchRequestDto
{
    public string MsisdnText { get; set; } = string.Empty; // For text input
}

public class BulkSearchResultDto
{
    public int TotalSearched { get; set; }
    public int FoundCount { get; set; }
    public int NotFoundCount { get; set; }
    public int InvalidCount { get; set; }
    public List<SearchResponseDto> Results { get; set; } = new();
    public List<string> InvalidMsisdns { get; set; } = new();
    public TimeSpan ProcessingTime { get; set; }
}
