namespace PlacementTracker.Api.Services;

// Checks the first bytes of an uploaded file.
// A real PDF always starts with "%PDF-", so renaming a .exe to .pdf is rejected.
public static class PdfValidator
{
    private static readonly byte[] PdfSignature = { 0x25, 0x50, 0x44, 0x46, 0x2D };

    public static async Task<bool> HasPdfSignatureAsync(IFormFile file)
    {
        if (file.Length < PdfSignature.Length)
        {
            return false;
        }

        await using var stream = file.OpenReadStream();
        var buffer = new byte[PdfSignature.Length];
        var read = await stream.ReadAsync(buffer);

        return read == PdfSignature.Length && buffer.SequenceEqual(PdfSignature);
    }
}
