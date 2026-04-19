namespace api.Helpers;

public static class MediaPathHelper
{
    public static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var normalized = path.Trim().Replace('\\', '/');

        if (normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("/"))
        {
            return normalized;
        }

        var wwwrootIndex = normalized.IndexOf("wwwroot/", StringComparison.OrdinalIgnoreCase);
        if (wwwrootIndex >= 0)
        {
            normalized = normalized[(wwwrootIndex + "wwwroot".Length)..];
            return normalized.StartsWith("/") ? normalized : "/" + normalized;
        }

        var uploadsIndex = normalized.IndexOf("uploads/", StringComparison.OrdinalIgnoreCase);
        if (uploadsIndex >= 0)
        {
            normalized = normalized[uploadsIndex..];
        }

        return normalized.StartsWith("/") ? normalized : "/" + normalized;
    }
}
