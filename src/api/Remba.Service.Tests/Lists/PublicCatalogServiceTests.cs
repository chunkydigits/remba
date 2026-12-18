using System.Text.Json;
using Moq;
using Remba.Model.Lists;
using Remba.Model.Users;
using Remba.Repository.Lists;
using Remba.Service.Lists;
using Remba.Service.Users;

namespace Remba.Service.Tests.Lists;

public class PublicCatalogServiceTests
{
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IListRepository> _lists = new();
    private readonly Mock<IEntryRepository> _entries = new();

    private PublicCatalogService CreateService() => new(_users.Object, _lists.Object, _entries.Object);

    [Fact]
    public async Task GetProfileAsync_WhenProfilePrivate_ThenReturnsNull()
    {
        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Private));

        var result = await CreateService().GetProfileAsync("@ada");

        Assert.Null(result);
        _lists.Verify(
            repository => repository.GetByOwnerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetProfileAsync_WhenPublic_ThenReturnsOnlyPublicLists()
    {
        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Public));
        _lists
            .Setup(repository => repository.GetByOwnerAsync("user1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                List("public-list", ListVisibility.Public, "Films"),
                List("private-list", ListVisibility.Private, "Notes")
            ]);

        var result = await CreateService().GetProfileAsync("ada");

        Assert.NotNull(result);
        Assert.Equal("ada", result.Username);
        Assert.Equal("Ada", result.DisplayName);
        var summary = Assert.Single(result.Lists);
        Assert.Equal("public-list", summary.Id);
        Assert.Equal("Films", summary.Name);
    }

    [Fact]
    public async Task GetListAsync_WhenListPrivate_ThenReturnsNull()
    {
        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Public));
        _lists
            .Setup(repository => repository.GetByIdAsync("user1", "private-list", It.IsAny<CancellationToken>()))
            .ReturnsAsync(List("private-list", ListVisibility.Private, "Notes"));

        var result = await CreateService().GetListAsync("ada", "private-list");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetListAsync_WhenProfilePrivateButListPublic_ThenReturnsList()
    {
        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Private));
        _lists
            .Setup(repository => repository.GetByIdAsync("user1", "public-list", It.IsAny<CancellationToken>()))
            .ReturnsAsync(List("public-list", ListVisibility.Public, "Films"));
        _entries
            .Setup(repository => repository.GetByListAsync("user1", "public-list", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await CreateService().GetListAsync("ada", "public-list");

        Assert.NotNull(result);
        Assert.False(result.OwnerProfilePublic);
        Assert.Equal("Films", result.Name);
    }

    [Fact]
    public async Task GetListAsync_WhenPublic_ThenOmitsPersonalFieldsAndPrivateAttributes()
    {
        var list = List("public-list", ListVisibility.Public, "Films");
        list.ViewSettings.PublicFields = ["director", "seen", "link"];
        list.ReferralLink = "https://example.com/video";
        list.ExternalLinks =
        [
            new ExternalLinkDbo { Url = "https://example.com/watch", Title = "Watch", Platform = "youtube" }
        ];
        list.Configuration.Attributes =
        [
            new ListAttributeDefinitionDbo { Key = "rating", Name = "Rating", Type = ListAttributeTypes.Text, IsPublic = true },
            new ListAttributeDefinitionDbo { Key = "note", Name = "Note", Type = ListAttributeTypes.Text, IsPublic = false }
        ];

        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Public));
        _lists
            .Setup(repository => repository.GetByIdAsync("user1", "public-list", It.IsAny<CancellationToken>()))
            .ReturnsAsync(list);
        _entries
            .Setup(repository => repository.GetByListAsync("user1", "public-list", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new EntryDbo
                {
                    Id = "entry1",
                    ListId = "public-list",
                    OwnerId = "user1",
                    EntityId = "entity1",
                    IdentifierType = "imdb",
                    IdentifierValue = "tt1",
                    Name = "Example",
                    ImageUrl = "https://example.com/poster.jpg",
                    Link = "https://example.com/film",
                    Director = "Director",
                    Author = "Should stay hidden",
                    Seen = true,
                    Read = true,
                    Order = 2,
                    Attributes = new Dictionary<string, JsonElement>
                    {
                        ["rating"] = JsonSerializer.SerializeToElement("9"),
                        ["note"] = JsonSerializer.SerializeToElement("private thought")
                    }
                }
            ]);

        var result = await CreateService().GetListAsync("ada", "public-list");

        Assert.NotNull(result);
        Assert.Equal("https://example.com/video", result.ReferralLink);
        Assert.Equal("https://example.com/watch", Assert.Single(result.ExternalLinks).Url);
        var attribute = Assert.Single(result.Attributes);
        Assert.Equal("rating", attribute.Key);

        var entry = Assert.Single(result.Entries);
        Assert.Equal("entity1", entry.EntityId);
        Assert.Equal("Director", entry.Director);
        Assert.Equal("https://example.com/film", entry.Link);
        Assert.Null(entry.Author);
        Assert.Equal("9", entry.Attributes["rating"]);
        Assert.False(entry.Attributes.ContainsKey("note"));
    }

    [Fact]
    public async Task CopyListAsync_WhenPublic_ThenCreatesPrivateUnpublishableCopyWithHiddenSourceNotes()
    {
        var list = List("public-list", ListVisibility.Public, "Films");
        list.ViewSettings.PublicFields = ["director"];
        list.Configuration.Attributes =
        [
            new ListAttributeDefinitionDbo
            {
                Key = "rating",
                Name = "Rating",
                Type = ListAttributeTypes.Text,
                IsPublic = true
            },
            new ListAttributeDefinitionDbo
            {
                Key = "note",
                Name = "Note",
                Type = ListAttributeTypes.Text,
                IsPublic = false
            }
        ];

        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Public));
        _users
            .Setup(service => service.GetByIdAsync("copier", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto { Id = "copier", Username = "bea", DisplayName = "Bea" });
        _lists
            .Setup(repository => repository.GetByIdAsync("user1", "public-list", It.IsAny<CancellationToken>()))
            .ReturnsAsync(list);
        _entries
            .Setup(repository => repository.GetByListAsync("user1", "public-list", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new EntryDbo
                {
                    Id = "entry1",
                    ListId = "public-list",
                    OwnerId = "user1",
                    EntityId = "entity1",
                    Name = "Example",
                    Director = "Director",
                    Author = "Hidden author",
                    Seen = true,
                    Read = true,
                    Order = 0,
                    Attributes = new Dictionary<string, JsonElement>
                    {
                        ["rating"] = JsonSerializer.SerializeToElement("9"),
                        ["note"] = JsonSerializer.SerializeToElement("private thought")
                    }
                }
            ]);

        ListDbo? savedList = null;
        EntryDbo? savedEntry = null;
        _lists
            .Setup(repository => repository.CreateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo created, CancellationToken _) =>
            {
                savedList = created;
                return created;
            });
        _entries
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo created, CancellationToken _) =>
            {
                savedEntry = created;
                return created;
            });

        var result = await CreateService().CopyListAsync("copier", "ada", "public-list");

        Assert.NotNull(result);
        Assert.NotNull(savedList);
        Assert.NotNull(savedEntry);
        Assert.Equal(ListVisibility.Private, result.Visibility);
        Assert.True(result.IsCopy);
        Assert.Equal("public-list", savedList.CopiedFromListId);
        Assert.Contains("@ada", savedList.CopySourceNote, StringComparison.Ordinal);
        Assert.Contains("entry1", savedEntry.CopySourceNote, StringComparison.Ordinal);
        Assert.Equal("Director", savedEntry.Director);
        Assert.Null(savedEntry.Author);
        Assert.Null(savedEntry.Seen);
        Assert.Null(savedEntry.Read);
        Assert.Equal("9", savedEntry.Attributes["rating"].GetString());
        Assert.False(savedEntry.Attributes.ContainsKey("note"));
        Assert.DoesNotContain(savedList.Configuration.Attributes, attribute => attribute.Key == "note");
        Assert.False(savedList.Configuration.Attributes.Single().IsPublic);

        var json = JsonSerializer.Serialize(result);
        Assert.DoesNotContain("Copied from", json, StringComparison.Ordinal);
        Assert.DoesNotContain("entry1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("public-list", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CopyListAsync_WhenListPrivate_ThenReturnsNull()
    {
        _users
            .Setup(service => service.GetByUsernameAsync("ada", It.IsAny<CancellationToken>()))
            .ReturnsAsync(User("ada", ProfileVisibility.Public));
        _lists
            .Setup(repository => repository.GetByIdAsync("user1", "private-list", It.IsAny<CancellationToken>()))
            .ReturnsAsync(List("private-list", ListVisibility.Private, "Notes"));

        var result = await CreateService().CopyListAsync("copier", "ada", "private-list");

        Assert.Null(result);
        _lists.Verify(
            repository => repository.CreateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static UserDto User(string username, string visibility) =>
        new()
        {
            Id = "user1",
            Username = username,
            DisplayName = "Ada",
            Email = "ada@example.com",
            Profile = new UserProfileDto { Bio = "Lists", Visibility = visibility }
        };

    private static ListDbo List(string id, string visibility, string name) =>
        new()
        {
            Id = id,
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Visibility = visibility,
            Name = name,
            Description = "Desc",
            Configuration = new ListConfigurationDbo { EntityType = "film" },
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow,
            AddedByUserId = "user1"
        };
}
