namespace SevenEleven.Core.Models;

public class SeasonProductOverview
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public string Barcode { get; init; } = "";
    public bool IsSeasonal { get; init; }
    public List<SeasonPeriod> SeasonPeriods { get; init; } = new();

    public bool IsInSeason(DateTime date) =>
        IsSeasonal && SeasonPeriods.Any(p => p.IsActive(date));

    public bool IsSoonInSeason(DateTime date) =>
        IsSeasonal && !IsInSeason(date) && SeasonPeriods.Any(p => p.IsUpcoming(date));

    public string SeasonStatus
    {
        get
        {
            if (!IsSeasonal) return "Ikke sæsonvare";
            if (IsInSeason(DateTime.Today)) return "I sæson nu";
            if (IsSoonInSeason(DateTime.Today)) return "Snart i sæson";
            return "Uden for sæson";
        }
    }

    public string NextSeason
    {
        get
        {
            var next = SeasonPeriods
                .Where(p => p.EndDate.Date >= DateTime.Today)
                .OrderBy(p => p.StartDate)
                .FirstOrDefault();
            return IsSeasonal && next is not null ? next.Period : "";
        }
    }
}
