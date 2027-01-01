using System.Text;
using AroniaSite.Cms.Docs;
using Microsoft.Extensions.FileProviders;

namespace AroniaSite.Tests;

/// <summary>The docs book's page count and the link text beside it.</summary>
public sealed class BookTests
{
    [Fact]
    public void The_page_count_is_the_page_tree_count()
    {
        Assert.Equal(930, Pages("%PDF-1.7\n1 0 obj\n<</Type/Pages/Count 930/Kids[2 0 R]>>\nendobj\n"));
    }

    [Fact]
    public void The_page_count_falls_back_to_the_page_objects()
    {
        Assert.Equal(2, Pages("%PDF-1.7\n1 0 obj\n<</Type/Pages/Kids[2 0 R 3 0 R]>>\nendobj\n2 0 obj\n<</Type/Page>>\nendobj\n3 0 obj\n<</Type/Page>>\nendobj\n"));
    }

    [Fact]
    public void A_file_with_no_pages_has_no_page_count() => Assert.Null(Pages("%PDF-1.7\n"));

    [Fact]
    public void The_link_text_has_the_page_count_and_the_size()
    {
        var file = new BookFile(15_000_000, "%PDF-1.7\n1 0 obj\n<</Type/Pages/Count 930/Kids[2 0 R]>>\nendobj\n");

        Assert.Equal("930 pages, 15 MB", Book.Describe(file));
    }

    [Fact]
    public void There_is_no_link_text_without_the_book() =>
        Assert.Null(Book.Describe(new BookFile(0, null)));

    private static int? Pages(string pdf)
    {
        using var stream = new MemoryStream(Encoding.Latin1.GetBytes(pdf));
        return Book.PageCount(stream);
    }

    private sealed class BookFile(long length, string? pdf) : IFileInfo
    {
        public bool Exists => pdf is not null;

        public long Length => length;

        public string? PhysicalPath => "aronia-book.pdf";

        public string Name => "aronia-book.pdf";

        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(Encoding.Latin1.GetBytes(pdf ?? ""));

        public IDirectoryContents GetDirectoryContents(string subpath) => throw new NotSupportedException();
    }
}
