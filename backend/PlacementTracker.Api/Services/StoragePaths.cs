namespace PlacementTracker.Api.Services;

// Where uploaded PDFs live.
//   Local development: <content root>/uploads
//   Render: set Storage__UploadsPath to the mounted disk, e.g. /var/data/uploads
// The database keeps storing paths like "uploads/resumes/abc.pdf", so this
// helper maps them to the real folder wherever uploads are kept.
public static class StoragePaths
{
    private const string UploadsPrefix = "uploads/";

    public static string GetUploadsRoot(
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        var configured = configuration["Storage:UploadsPath"];

        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "uploads")
            : configured;
    }

    public static string Resolve(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        string relativePath)
    {
        var normalised = relativePath.Replace('\\', '/');

        if (normalised.StartsWith(UploadsPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(
                GetUploadsRoot(environment, configuration),
                normalised[UploadsPrefix.Length..]);
        }

        return Path.Combine(environment.ContentRootPath, normalised);
    }
}
