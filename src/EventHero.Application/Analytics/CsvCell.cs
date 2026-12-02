namespace EventHero.Application.Analytics;

// One safe cell of a CSV file
public static class CsvCell
{
    public static string Safe(string? value)
    {
        var v = value ?? "";
        // A visitor could write a title like =HYPERLINK(...): Excel would run it. The ' makes it plain text.
        if (v.Length > 0 && v[0] is '=' or '+' or '-' or '@' or '\t' or '\r') v = "'" + v;
        return v.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
