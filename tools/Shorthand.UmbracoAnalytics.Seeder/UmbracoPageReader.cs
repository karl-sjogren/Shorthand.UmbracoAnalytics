using Microsoft.EntityFrameworkCore;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Seeder;

public class UmbracoPageReader : IUmbracoPageReader {
    // Published (isDraft = 0) primary URL segments of documents that aren't in the recycle bin
    private const string _documentsQuery = """
        SELECT
            CAST(n.id AS int) AS Id,
            CAST(n.parentId AS int) AS ParentId,
            CAST(n.level AS int) AS Level,
            CAST(n.sortOrder AS int) AS SortOrder,
            n.uniqueId AS [Key],
            u.urlSegment AS UrlSegment,
            CAST(u.languageId AS int) AS LanguageId
        FROM umbracoNode n
        INNER JOIN umbracoDocumentUrl u ON u.uniqueId = n.uniqueId
        WHERE n.trashed = 0
            AND n.nodeObjectType = 'C66BA18E-EAF3-4CFF-8A22-41B16D66A972'
            AND u.isDraft = 0
            AND u.isPrimary = 1
        """;

    private readonly AnalyticsDbContext _context;

    public UmbracoPageReader(AnalyticsDbContext context) {
        _context = context;
    }

    public async Task<IReadOnlyList<SeedPage>> GetPagesAsync(CancellationToken cancellationToken) {
        var tableExists = await _context
            .Database
            .SqlQuery<int>($"SELECT CASE WHEN OBJECT_ID('umbracoDocumentUrl') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .SingleAsync(cancellationToken);

        if(tableExists == 0) {
            return [];
        }

        var rows = await _context
            .Database
            .SqlQueryRaw<UmbracoDocumentRow>(_documentsQuery)
            .ToListAsync(cancellationToken);

        return BuildPages(rows);
    }

    /// <summary>
    /// Builds paths the way Umbraco routes them by default: the first root is <c>/</c> and its segment is left out
    /// of its descendants' paths. Documents below other roots or below unpublished documents are skipped.
    /// </summary>
    internal static IReadOnlyList<SeedPage> BuildPages(IReadOnlyList<UmbracoDocumentRow> rows) {
        var documents = rows
            .GroupBy(row => row.Id)
            .Select(group => group.OrderBy(row => row.LanguageId).First())
            .ToDictionary(row => row.Id);

        var root = documents
            .Values
            .Where(document => document.Level == 1)
            .OrderBy(document => document.SortOrder)
            .FirstOrDefault();

        if(root is null) {
            return [];
        }

        var pages = new List<SeedPage> { new("/", root.Key) };
        var descendants = documents
            .Values
            .Where(document => document.Level > 1)
            .OrderBy(document => document.Level)
            .ThenBy(document => document.SortOrder);

        foreach(var document in descendants) {
            var path = GetPath(document, root, documents);
            if(path is null) {
                continue;
            }

            pages.Add(new SeedPage(path, document.Key));
        }

        return pages;
    }

    private static string? GetPath(UmbracoDocumentRow document, UmbracoDocumentRow root, Dictionary<int, UmbracoDocumentRow> documents) {
        var segments = new List<string>();
        var current = document;

        while(current.Id != root.Id) {
            segments.Add(current.UrlSegment);

            if(!documents.TryGetValue(current.ParentId, out var parent)) {
                return null;
            }

            current = parent;
        }

        segments.Reverse();

        return $"/{string.Join('/', segments)}/";
    }
}

internal sealed class UmbracoDocumentRow {
    public required int Id { get; set; }
    public required int ParentId { get; set; }
    public required int Level { get; set; }
    public required int SortOrder { get; set; }
    public required Guid Key { get; set; }
    public required string UrlSegment { get; set; }
    public int? LanguageId { get; set; }
}
