namespace PlacementTracker.Api.Dtos;

// Numbers and grouped counts for the admin analytics page
public class AnalyticsResponse
{
    public int TotalStudents { get; set; }
    public int TotalOpenings { get; set; }
    public int TotalApplications { get; set; }

    // Students with at least one accepted offer
    public int SelectedStudents { get; set; }

    // Percentage (0-100) of students with at least one accepted offer
    public double PlacementRate { get; set; }

    public int PendingOffers { get; set; }
    public int AcceptedOffers { get; set; }
    public int DeclinedOffers { get; set; }

    public List<FunnelStage> Funnel { get; set; } = new();
    public List<BranchOfferStat> OffersByBranch { get; set; } = new();
    public List<CompanyOfferStat> OffersByCompany { get; set; } = new();
    public List<WeekApplicationStat> ApplicationsPerWeek { get; set; } = new();
}

// How many applications ever reached a stage
public class FunnelStage
{
    public string Stage { get; set; } = string.Empty;
    public int Count { get; set; }
}

// How many students were selected for one company
public class CompanyOfferStat
{
    public string Company { get; set; } = string.Empty;
    public int Count { get; set; }
}

// Applications received in one week
public class WeekApplicationStat
{
    public DateTime WeekStart { get; set; }
    public int Count { get; set; }
}
