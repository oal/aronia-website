using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileProviders;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// The docs as a book: the PDF that <c>book/build.py</c> writes into wwwroot. The docs' front page links to it, with its
/// page count and size.
/// </summary>
public static class Book
{
    /// <summary>The book's file name in wwwroot.</summary>
    public const string FileName = "aronia-book.pdf";

    /// <summary>The pages and size shown beside the link, such as "930 pages, 19 MB", or null when there is no book.</summary>
    public static string? Describe(IFileInfo file)
    {
        if (!file.Exists)
        {
            return null;
        }
        var size = FormattableString.Invariant($"{file.Length / 1e6:0} MB");
        return PageCount(file) is { } pages
            ? FormattableString.Invariant($"{pages:N0} pages, {size}")
            : size;
    }

    /// <summary>The number of pages in the book's PDF, or null when it has none the reader can find.</summary>
    public static int? PageCount(IFileInfo file)
    {
        if (!file.Exists)
        {
            return null;
        }
        var key = file.PhysicalPath ?? file.Name;
        lock (Gate)
        {
            if (_cached.Key == key && _cached.Length == file.Length && _cached.Modified == file.LastModified)
            {
                return _cached.Pages;
            }
        }
        int? pages;
        try
        {
            using var stream = file.CreateReadStream();
            pages = PageCount(stream);
        }
        catch (IOException)
        {
            return null;
        }
        lock (Gate)
        {
            _cached = (key, file.Length, file.LastModified, pages);
        }
        return pages;
    }

    /// <summary>
    /// The number of pages in a PDF: the root page tree's <c>/Count</c>, which Typst writes in the first object of the book's
    /// PDF, or else the number of <c>/Type/Page</c> objects.
    /// </summary>
    public static int? PageCount(Stream stream)
    {
        using var pdf = new MemoryStream();
        stream.CopyTo(pdf);
        var text = Encoding.Latin1.GetString(pdf.GetBuffer(), 0, (int)pdf.Length);
        var counts = PageTreeCount.Matches(text)
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .ToArray();
        if (counts.Length > 0)
        {
            return counts.Max();
        }
        var pages = PageObject.Matches(text).Count;
        return pages > 0 ? pages : null;
    }

    // The page tree's count, such as /Type/Pages/Count 930, kept within one object.
    private static readonly Regex PageTreeCount = new(@"/Type\s*/Pages(?:(?!endobj)[\s\S]){0,8192}?/Count\s+(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // One page object, as a fallback for a PDF whose page tree has no count near the start.
    private static readonly Regex PageObject = new(@"/Type\s*/Page(?![A-Za-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly object Gate = new();

    private static (string? Key, long Length, DateTimeOffset Modified, int? Pages) _cached;
}
