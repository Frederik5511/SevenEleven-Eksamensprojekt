namespace SevenEleven.Core.Models;

public class SeasonPeriod
{
    public const int UpcomingDays = 14;

    public int SeasonPeriodId { get; init; }
    public int ProductId { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }

    public bool IsActive(DateTime date) =>
        date.Date >= StartDate.Date && date.Date <= EndDate.Date;

    public bool IsUpcoming(DateTime date) =>
        StartDate.Date > date.Date && StartDate.Date <= date.Date.AddDays(UpcomingDays);

    public bool Overlaps(DateTime startDate, DateTime endDate) =>
        StartDate.Date <= endDate.Date && startDate.Date <= EndDate.Date;

    public string Period => $"{StartDate:dd-MM-yyyy} – {EndDate:dd-MM-yyyy}";
}
