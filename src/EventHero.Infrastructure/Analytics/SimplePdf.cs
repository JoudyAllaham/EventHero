using System.Globalization;
using System.Text;

namespace EventHero.Infrastructure.Analytics;

// Writes a simple PDF (text and bars) without any extra package.
// It uses the fonts every PDF reader has, so it supports English letters only (others become "?").
public class SimplePdf
{
    private const int Width = 595, Height = 842, Margin = 50; // A4
    private readonly List<StringBuilder> _pages = [];
    private double _y;

    public SimplePdf() => NewPage();

    public void Title(string text) { Space(26); Text(text, Margin, 20, bold: true); }
    public void Heading(string text) { Space(34, keepWith: 60); Text(text, Margin, 13, bold: true); }
    public void Line(string text) { Space(17); Text(text, Margin, 10); }

    // Name, bar, number
    public void Bar(string name, double value, double max, string label)
    {
        Space(17);
        Text(Cut(name, 34), Margin, 10);
        var width = max <= 0 ? 0 : value / max * 220;
        _pages[^1].Append(string.Create(CultureInfo.InvariantCulture, $"0.122 0.373 0.408 rg {Margin + 190} {_y - 2:0.##} {width:0.##} 9 re f\n"));
        Text(label, Margin + 196 + width, 10);
    }

    public byte[] Build()
    {
        // PDF = numbered objects + a table that says at which byte each object starts
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Count {_pages.Count} /Kids [{string.Join(" ", _pages.Select((_, i) => $"{5 + i * 2} 0 R"))}] >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
        };
        for (var i = 0; i < _pages.Count; i++)
        {
            var content = _pages[i].ToString();
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Width} {Height}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + i * 2} 0 R >>");
            objects.Add($"<< /Length {content.Length} >>\nstream\n{content}endstream");
        }

        var pdf = new StringBuilder("%PDF-1.4\n");
        var starts = new List<int>();
        for (var i = 0; i < objects.Count; i++)
        {
            starts.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var table = pdf.Length;
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var s in starts) pdf.Append($"{s:0000000000} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{table}\n%%EOF");
        return Encoding.Latin1.GetBytes(pdf.ToString()); // one letter = one byte, so the positions are right
    }

    private void Text(string text, double x, int size, bool bold = false) =>
        _pages[^1].Append(string.Create(CultureInfo.InvariantCulture, $"0.05 0.07 0.09 rg BT /F{(bold ? 2 : 1)} {size} Tf {x:0.##} {_y:0.##} Td ({Escape(text)}) Tj ET\n"));

    private void Space(double height, double keepWith = 0)
    {
        if (_y - height - keepWith < Margin) NewPage();
        _y -= height;
    }

    private void NewPage()
    {
        _pages.Add(new StringBuilder());
        _y = Height - Margin;
    }

    private static string Cut(string s, int max) => s.Length > max ? s[..(max - 3)] + "..." : s;

    // ( ) \ have a meaning in PDF; letters outside English become "?"
    private static string Escape(string s)
    {
        var sb = new StringBuilder();
        foreach (var c in s)
        {
            if (c is '(' or ')' or '\\') sb.Append('\\').Append(c);
            else sb.Append(c is >= ' ' and <= '~' ? c : '?');
        }
        return sb.ToString();
    }
}
