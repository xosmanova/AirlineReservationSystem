using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Models.Airlines;

public class AirlinesIndexViewModel
{
    public List<AirlineItemViewModel> Airlines { get; set; } = [];
    public string? Search { get; set; }
    public PaginationModel Pagination { get; set; } = new();
}
