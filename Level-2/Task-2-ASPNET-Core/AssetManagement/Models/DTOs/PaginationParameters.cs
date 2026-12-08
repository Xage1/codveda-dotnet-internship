namespace AssetManagement.Models.DTOs;

public class PaginationParameters
{
    private int _pageNumber = 1;
    private int _pageSize = 20;

    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = Math.Clamp(value, 1, 1000000);
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = Math.Clamp(value, 1, 100);
    }

    public int Skip => (PageNumber - 1) * PageSize;
}
