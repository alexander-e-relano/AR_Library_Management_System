namespace Library.Web;

public static class StaffRoutes
{
    public static bool IsDesk(string relativePath)
    {
        var path = PathOnly(relativePath);
        return path is "staff" or "desk" || path.StartsWith("staff/", StringComparison.Ordinal) || path.StartsWith("desk/", StringComparison.Ordinal);
    }

    public static bool IsLogin(string relativePath)
    {
        var path = PathOnly(relativePath);
        return path is "staff/login" or "desk/login";
    }

    public static string SafeReturn(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
            return "staff";

        var value = candidate.Trim();
        if (value.Contains("://", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal) || value.Contains('\\'))
            return "staff";

        value = value.TrimStart('/');
        if (IsLogin(value))
            return "staff";

        return IsDesk(value) ? value : "staff";
    }

    public static string? QueryValue(string uri, string name)
    {
        var query = uri.Split('#', 2)[0];
        var mark = query.IndexOf('?', StringComparison.Ordinal);
        if (mark < 0)
            return null;

        foreach (var part in query[(mark + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split('=', 2);
            if (bits.Length == 2 && bits[0] == name)
                return Uri.UnescapeDataString(bits[1].Replace("+", " "));
        }

        return null;
    }

    private static string PathOnly(string relative) =>
        relative.Split('?', '#')[0].Trim().TrimStart('/');
}
