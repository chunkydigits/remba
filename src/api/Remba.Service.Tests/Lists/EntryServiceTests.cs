using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Remba.Model.Entities;
using Remba.Model.Lists;
using Remba.Repository.Entities;
using Remba.Repository.Lists;
using Remba.Service.Entities;
using Remba.Service.Lists;

namespace Remba.Service.Tests.Lists;

public class EntryServiceTests
{
    private readonly Mock<IListShareService> _listShareService = new();
    private readonly Mock<IEntryRepository> _entryRepository = new();
    private readonly Mock<IEntityRepository> _entityRepository = new();
    private readonly Mock<IEntityLookupService> _lookupService = new();
    private readonly Mock<ITmdbWatchProviderService> _tmdbWatchProviderService = new();
    private readonly Mock<Remba.Service.Users.IUserService> _userService = new();

    private EntryService CreateService()
    {
        _listShareService
            .Setup(service => service.GetSharesForMemberAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _userService
            .Setup(service => service.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string userId, CancellationToken _) => new Remba.Model.Users.UserDto
            {
                Id = userId,
                Username = "tester",
                DisplayName = "Tester"
            });
        _tmdbWatchProviderService.SetupGet(service => service.IsConfigured).Returns(false);
        _tmdbWatchProviderService.SetupGet(service => service.DefaultRegion).Returns("GB");

        return new(
            _entryRepository.Object,
            _entityRepository.Object,
            _lookupService.Object,
            _tmdbWatchProviderService.Object,
            _listShareService.Object,
            _userService.Object,
            NullLogger<EntryService>.Instance);
    }

    private static ListDbo SampleList(string entityType = "film") =>
        new()
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Films",
            Configuration = new ListConfigurationDbo { EntityType = entityType },
            ViewSettings = new ListViewSettingsDbo()
        };

    private void SetupListAccess(ListDbo list, string role = ListShareRoles.Owner)
    {
        var access = new ListAccessContext { List = list, Role = role };
        _listShareService
            .Setup(service => service.RequireAccessAsync(
                "user1",
                list.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(access);
        _listShareService
            .Setup(service => service.GetSharesForMemberAsync("user1", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ThenShouldCreateEntityAndEntry()
    {
        SetupListAccess(SampleList());
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest { Name = "  The Matrix  " });

        Assert.Equal("The Matrix", result.Name);
        Assert.Equal(1, result.Order);
    }

    [Fact]
    public async Task CreateAsync_WhenImdbIdentifier_ThenShouldEnrichDirectorAndActors()
    {
        SetupListAccess(SampleList("film"));
        _lookupService
            .Setup(service => service.GetByIdentifierAsync(
                "film",
                EntityIdentifierTypes.ImdbId,
                "tt0133093",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new EntitySearchResultDto
                {
                    Name = "The Matrix",
                    Director = "Lana Wachowski, Lilly Wachowski",
                    Actors = "Keanu Reeves, Laurence Fishburne",
                    Genre = "Action, Sci-Fi",
                    Link = "https://www.imdb.com/title/tt0133093/"
                });
        _entityRepository
            .Setup(repository => repository.FindByIdentifierAsync(
                EntityIdentifierTypes.ImdbId,
                "tt0133093",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo?)null);
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest
            {
                Name = "The Matrix",
                Identifier = new EntityIdentifierRequest
                {
                    Type = EntityIdentifierTypes.ImdbId,
                    Value = "tt0133093"
                }
            });

        Assert.Equal("Lana Wachowski, Lilly Wachowski", result.Director);
        Assert.Contains("Keanu Reeves", result.Actors);
        Assert.Equal("Action, Sci-Fi", result.Genre);
    }

    [Fact]
    public async Task CreateAsync_WhenBook_ThenShouldDefaultReadFalse()
    {
        SetupListAccess(SampleList("book"));
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest { Name = "The Hobbit", Author = "J.R.R. Tolkien" });

        Assert.Equal("J.R.R. Tolkien", result.Author);
        Assert.False(result.Read);
    }

    [Fact]
    public async Task CreateAsync_WhenCountry_ThenShouldDefaultVisitedFalse()
    {
        SetupListAccess(SampleList("country"));
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest { Name = "Japan" });

        Assert.Equal("Japan", result.Name);
        Assert.False(result.Visited);
    }

    [Fact]
    public async Task CreateAsync_WhenFilm_ThenShouldDefaultSeenFalse()
    {
        SetupListAccess(SampleList("film"));
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest { Name = "Inception" });

        Assert.Equal("Inception", result.Name);
        Assert.False(result.Seen);
        Assert.Null(result.SeenAt);
    }

    [Fact]
    public async Task UpdateAsync_WhenMarkingSeen_ThenShouldStampSeenAt()
    {
        var existing = new EntryDbo
        {
            Id = "entry1",
            ListId = "list1",
            OwnerId = "user1",
            Name = "Inception",
            Seen = false,
            SeenAt = null,
            Order = 1,
            Added = DateTime.UtcNow.AddDays(-1)
        };
        SetupListAccess(SampleList("film"));
        _entryRepository
            .Setup(repository => repository.GetByIdAsync("user1", "entry1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _entryRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var before = DateTime.UtcNow;
        var result = await CreateService().UpdateAsync(
            "user1",
            "list1",
            "entry1",
            new UpdateEntryRequest { Seen = true });

        Assert.True(result.Seen);
        Assert.NotNull(result.SeenAt);
        Assert.True(result.SeenAt >= before);
    }

    [Fact]
    public async Task GetByListAsync_WhenQueryProvided_ThenShouldFilterAndSort()
    {
        SetupListAccess(SampleList("book"));
        _entryRepository
            .Setup(repository => repository.GetByListAsync("user1", "list1", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new EntryDbo
                {
                    Id = "1",
                    Name = "The Hobbit",
                    Author = "Tolkien",
                    Read = true,
                    Order = 2
                },
                new EntryDbo
                {
                    Id = "2",
                    Name = "Dune",
                    Author = "Herbert",
                    Read = false,
                    Order = 1
                }
            ]);

        var results = await CreateService().GetByListAsync(
            "user1",
            "list1",
            new EntryQuery { Q = "hobbit", SortBy = "name" });

        Assert.Single(results);
        Assert.Equal("The Hobbit", results[0].Name);
    }

    [Fact]
    public async Task GetListIdsContainingAsync_WhenIdentifierProvided_ThenShouldQueryRepository()
    {
        _entryRepository
            .Setup(repository => repository.FindActiveListIdsContainingAsync(
                "user1",
                "isbn",
                "9780000000000",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "list1", "list2" });

        var results = await CreateService().GetListIdsContainingAsync(
            "user1",
            "isbn",
            "9780000000000",
            null);

        Assert.Equal(2, results.Count);
        Assert.Contains("list1", results);
        Assert.Contains("list2", results);
    }

    [Fact]
    public async Task SoftDeleteAsync_WhenValid_ThenShouldMarkDeleted()
    {
        SetupListAccess(SampleList());
        _entryRepository
            .Setup(repository => repository.GetByIdAsync("user1", "entry1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new EntryDbo
                {
                    Id = "entry1",
                    ListId = "list1",
                    OwnerId = "user1",
                    EntityId = "entity1",
                    Name = "Item",
                    RecordType = ListRecordTypes.Entry,
                    Order = 1
                });
        _entryRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        await CreateService().SoftDeleteAsync("user1", "list1", "entry1");

        _entryRepository.Verify(
            repository => repository.UpdateAsync(
                It.Is<EntryDbo>(entry => entry.Deleted != null && entry.DeletedByUserId == "user1"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenListAcceptsSeveralTypesAndTypeOmitted_ThenShouldReject()
    {
        var list = SampleList();
        list.Configuration.EntityType = null;
        list.Configuration.EntityTypes = ["film", "tv"];
        SetupListAccess(list);

        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(
                "user1",
                "list1",
                new CreateEntryRequest { Name = "WandaVision" }));

        Assert.Equal("Choose which type you are adding.", error.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenListAcceptsSeveralTypes_ThenShouldSearchTheChosenType()
    {
        var list = SampleList();
        list.Name = "Marvel";
        list.Configuration.EntityType = null;
        list.Configuration.EntityTypes = ["film", "tv"];
        SetupListAccess(list);
        _lookupService
            .Setup(service => service.GetByIdentifierAsync(
                "tv",
                EntityIdentifierTypes.ImdbId,
                "tt9140560",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EntitySearchResultDto { Name = "WandaVision" });
        _entityRepository
            .Setup(repository => repository.FindByIdentifierAsync(
                EntityIdentifierTypes.ImdbId,
                "tt9140560",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo?)null);
        _entityRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntityDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntityDbo entity, CancellationToken _) => entity);
        _entryRepository
            .Setup(repository => repository.FindActiveByEntityAsync(
                "user1",
                "list1",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo?)null);
        _entryRepository
            .Setup(repository => repository.GetNextOrderAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _entryRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<EntryDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntryDbo entry, CancellationToken _) => entry);

        var result = await CreateService().CreateAsync(
            "user1",
            "list1",
            new CreateEntryRequest
            {
                Name = "WandaVision",
                EntityType = "TV",
                Identifier = new EntityIdentifierRequest
                {
                    Type = EntityIdentifierTypes.ImdbId,
                    Value = "tt9140560"
                }
            });

        Assert.Equal("tv", result.EntityType);
        Assert.Equal("WandaVision", result.Name);
        _entityRepository.Verify(
            repository => repository.CreateAsync(
                It.Is<EntityDbo>(entity => entity.Type == "tv"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenTypeIsNotAccepted_ThenShouldReject()
    {
        SetupListAccess(SampleList("film"));

        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(
                "user1",
                "list1",
                new CreateEntryRequest { Name = "Dune", EntityType = "book" }));

        Assert.Equal("This list does not accept that type.", error.Message);
    }
}
