namespace Shorthand.UmbracoAnalytics.Seeder.Tests;

public class UmbracoPageReaderTests {
    private static readonly Guid _homeKey = Guid.NewGuid();
    private static readonly Guid _blogKey = Guid.NewGuid();
    private static readonly Guid _postKey = Guid.NewGuid();

    [Fact]
    public void BuildPages_NestedDocuments_BuildsPathsWithoutTheRootSegment() {
        // Arrange
        var rows = new List<UmbracoDocumentRow> {
            CreateRow(1, -1, 1, _homeKey, "home"),
            CreateRow(2, 1, 2, _blogKey, "blog"),
            CreateRow(3, 2, 3, _postKey, "my-post")
        };

        // Act
        var pages = UmbracoPageReader.BuildPages(rows);

        // Assert
        pages.ShouldBe([
            new SeedPage("/", _homeKey),
            new SeedPage("/blog/", _blogKey),
            new SeedPage("/blog/my-post/", _postKey)
        ]);
    }

    [Fact]
    public void BuildPages_UnpublishedParent_SkipsDescendants() {
        // Arrange
        var rows = new List<UmbracoDocumentRow> {
            CreateRow(1, -1, 1, _homeKey, "home"),
            CreateRow(3, 2, 3, _postKey, "my-post")
        };

        // Act
        var pages = UmbracoPageReader.BuildPages(rows);

        // Assert
        pages.Select(x => x.Path).ShouldBe(["/"]);
    }

    [Fact]
    public void BuildPages_SeveralRoots_UsesFirstRootBySortOrder() {
        // Arrange
        var rows = new List<UmbracoDocumentRow> {
            CreateRow(10, -1, 1, Guid.NewGuid(), "settings", sortOrder: 1),
            CreateRow(11, 10, 2, Guid.NewGuid(), "footer"),
            CreateRow(1, -1, 1, _homeKey, "home", sortOrder: 0),
            CreateRow(2, 1, 2, _blogKey, "blog")
        };

        // Act
        var pages = UmbracoPageReader.BuildPages(rows);

        // Assert
        pages.Select(x => x.Path).ShouldBe(["/", "/blog/"]);
        pages[0].ContentKey.ShouldBe(_homeKey);
    }

    [Fact]
    public void BuildPages_SeveralLanguages_UsesLowestLanguageId() {
        // Arrange
        var rows = new List<UmbracoDocumentRow> {
            CreateRow(1, -1, 1, _homeKey, "home"),
            CreateRow(2, 1, 2, _blogKey, "blogg", languageId: 2),
            CreateRow(2, 1, 2, _blogKey, "blog", languageId: 1)
        };

        // Act
        var pages = UmbracoPageReader.BuildPages(rows);

        // Assert
        pages.Select(x => x.Path).ShouldBe(["/", "/blog/"]);
    }

    [Fact]
    public void BuildPages_NoRows_ReturnsEmpty() {
        // Act
        var pages = UmbracoPageReader.BuildPages([]);

        // Assert
        pages.ShouldBeEmpty();
    }

    private static UmbracoDocumentRow CreateRow(int id, int parentId, int level, Guid key, string urlSegment, int sortOrder = 0, int? languageId = 1) =>
        new() {
            Id = id,
            ParentId = parentId,
            Level = level,
            SortOrder = sortOrder,
            Key = key,
            UrlSegment = urlSegment,
            LanguageId = languageId
        };
}
