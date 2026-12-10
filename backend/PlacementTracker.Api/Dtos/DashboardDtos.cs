namespace PlacementTracker.Api.Dtos;

// Numbers for the admin overview cards
public class DashboardResponse
{
    public int Openings { get; set; }
    public int Students { get; set; }
    public int Applications { get; set; }
    public int Applied { get; set; }
    public int Shortlisted { get; set; }
    public int Interview { get; set; }
    public int Selected { get; set; }
    public int Rejected { get; set; }
    public List<BranchOfferStat> OffersByBranch { get; set; } = new();
}

// How many students from one branch have been selected
public class BranchOfferStat
{
    public string Branch { get; set; } = string.Empty;
    public int Count { get; set; }
}
