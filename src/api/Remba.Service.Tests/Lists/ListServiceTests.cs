using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Remba.Model.Lists;
using Remba.Repository.Lists;
using Remba.Service.Lists;

namespace Remba.Service.Tests.Lists;

public class ListServiceTests
{
    private readonly Mock<IListRepository> _repository = new();
    private readonly Mock<IListShareService> _shareService = new();

    private ListService CreateService()
    {
        _shareService
            .Setup(service => service.GetMembersAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _shareService
            .Setup(service => service.GetSharesForMemberAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _shareService
            .Setup(service => service.RemoveAllSharesForListAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _shareService
            .Setup(service => service.SyncListNameAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _shareService
            .Setup(service => service.RequireAccessAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string userId, string listId, CancellationToken cancellationToken) =>
            {
                var list = _repository.Object.GetByIdAsync(userId, listId, cancellationToken).GetAwaiter().GetResult();
                if (list is null)
                {
                    throw new KeyNotFoundException("List was not found.");
                }

                return new ListAccessContext { List = list, Role = ListShareRoles.Owner };
            });

        return new ListService(_repository.Object, _shareService.Object, NullLogger<ListService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ThenShouldCreatePrivateListByDefault()
    {
        _repository
            .Setup(repository => repository.CreateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.CreateAsync(
            "user1",
            new CreateListRequest { Name = "  Films to Watch  ", Description = " Weekend picks " });

        Assert.Equal("Films to Watch", result.Name);
        Assert.Equal("Weekend picks", result.Description);
        Assert.Equal(ListVisibility.Private, result.Visibility);
        Assert.Equal("manual", result.ViewSettings.SortBy);
        Assert.True(result.IsOwned);
        Assert.Equal(ListShareRoles.Owner, result.MyRole);
        _repository.Verify(
            repository => repository.CreateAsync(
                It.Is<ListDbo>(list =>
                    list.OwnerId == "user1"
                    && list.RecordType == ListRecordTypes.List
                    && list.Visibility == ListVisibility.Private),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenCopyIsPublished_ThenShouldReject()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Films",
            Visibility = ListVisibility.Private,
            CopiedFromListId = "source-list",
            CopySourceNote = "Copied from @ada list source-list.",
            Configuration = new ListConfigurationDbo(),
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow,
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var service = CreateService();

        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateAsync("user1", "list1", new UpdateListRequest { Visibility = ListVisibility.Public }));

        Assert.Equal("Copied lists can't be published.", error.Message);
        _repository.Verify(
            repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenListMissing_ThenShouldThrowNotFound()
    {
        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.UpdateAsync("user1", "missing", new UpdateListRequest { Name = "Renamed" }));
    }

    [Fact]
    public async Task UpdateAsync_WhenAttributesProvided_ThenShouldReplaceListConfigurationAttributes()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Books",
            Visibility = ListVisibility.Private,
            Configuration = new ListConfigurationDbo
            {
                EntityType = "book",
                Attributes =
                [
                    new ListAttributeDefinitionDbo
                    {
                        Key = "old",
                        Name = "Old",
                        Type = ListAttributeTypes.Text,
                        Scope = "entry"
                    }
                ]
            },
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow.AddDays(-1),
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.UpdateAsync(
            "user1",
            "list1",
            new UpdateListRequest
            {
                Attributes =
                [
                    new ListAttributeDefinitionRequest
                    {
                        Name = "Page count",
                        Description = "Total pages",
                        Type = "number"
                    },
                    new ListAttributeDefinitionRequest
                    {
                        Name = "Finished",
                        Type = "true/false"
                    },
                    new ListAttributeDefinitionRequest
                    {
                        Name = "Cities",
                        Type = "list"
                    }
                ]
            });

        Assert.Equal(3, result.Attributes.Count);
        Assert.Equal("page-count", result.Attributes[0].Key);
        Assert.Equal("Page count", result.Attributes[0].Name);
        Assert.Equal("Total pages", result.Attributes[0].Description);
        Assert.Equal(ListAttributeTypes.Number, result.Attributes[0].Type);
        Assert.Equal("finished", result.Attributes[1].Key);
        Assert.Equal(ListAttributeTypes.Boolean, result.Attributes[1].Type);
        Assert.Equal("cities", result.Attributes[2].Key);
        Assert.Equal(ListAttributeTypes.List, result.Attributes[2].Type);
        Assert.All(result.Attributes, attribute => Assert.Equal("entry", attribute.Scope));
        Assert.Contains("page-count", result.ViewSettings.VisibleFields);
        Assert.Contains("finished", result.ViewSettings.VisibleFields);
        Assert.Contains("cities", result.ViewSettings.VisibleFields);
    }

    [Fact]
    public async Task UpdateViewSettingsAsync_WhenValid_ThenShouldPersistSettings()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Books",
            Visibility = ListVisibility.Private,
            Configuration = new ListConfigurationDbo(),
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow.AddDays(-1),
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.UpdateViewSettingsAsync(
            "user1",
            "list1",
            new UpdateListViewSettingsRequest
            {
                SortBy = "name",
                SortDirection = "descending",
                ViewMode = "grid",
                VisibleFields = ["name", "Author", "read"]
            });

        Assert.Equal("name", result.ViewSettings.SortBy);
        Assert.Equal(ListSortDirections.Descending, result.ViewSettings.SortDirection);
        Assert.Equal(ListViewModes.Grid, result.ViewSettings.ViewMode);
        Assert.Equal(["name", "author", "read"], result.ViewSettings.VisibleFields);
    }

    [Fact]
    public async Task UpdateAsync_WhenReferralLinkProvided_ThenShouldPersistAbsoluteUrl()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Books",
            Visibility = ListVisibility.Private,
            Configuration = new ListConfigurationDbo(),
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow.AddDays(-1),
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.UpdateAsync(
            "user1",
            "list1",
            new UpdateListRequest { ReferralLink = " https://example.com/inspiration " });

        Assert.Equal("https://example.com/inspiration", result.ReferralLink);
    }

    [Fact]
    public async Task UpdateAsync_WhenExternalLinksProvided_ThenShouldKeepOnlyHttpLinks()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Books",
            Visibility = ListVisibility.Private,
            Configuration = new ListConfigurationDbo(),
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow.AddDays(-1),
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.UpdateAsync(
            "user1",
            "list1",
            new UpdateListRequest
            {
                ExternalLinks =
                [
                    new ExternalLinkRequest
                    {
                        Url = " https://example.com/video ",
                        Title = " The video ",
                        Platform = "YouTube"
                    }
                ]
            });

        var link = Assert.Single(result.ExternalLinks);
        Assert.Equal("https://example.com/video", link.Url);
        Assert.Equal("The video", link.Title);
        Assert.Equal("youtube", link.Platform);
    }

    [Fact]
    public async Task UpdateViewSettingsAsync_WhenPublicFieldsIncludePersonalFlags_ThenShouldDropThem()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Films",
            Visibility = ListVisibility.Public,
            Configuration = new ListConfigurationDbo(),
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow.AddDays(-1),
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var service = CreateService();

        var result = await service.UpdateViewSettingsAsync(
            "user1",
            "list1",
            new UpdateListViewSettingsRequest { PublicFields = ["director", "seen", "read"] });

        Assert.Equal(["director"], result.ViewSettings.PublicFields);
    }

    [Fact]
    public async Task DeleteAsync_WhenOwned_ThenShouldDelete()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Books",
            Added = DateTime.UtcNow,
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var service = CreateService();

        await service.DeleteAsync("user1", "list1");

        _repository.Verify(
            repository => repository.DeleteAsync("user1", "list1", It.IsAny<CancellationToken>()),
            Times.Once);
        _shareService.Verify(
            service => service.RemoveAllSharesForListAsync("user1", "list1", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenOneEntityType_ThenShouldKeepItAsThePrimaryType()
    {
        _repository
            .Setup(repository => repository.CreateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var result = await CreateService().CreateAsync(
            "user1",
            new CreateListRequest { Name = "Films", EntityTypes = ["Film"] });

        Assert.Equal("film", result.EntityType);
        Assert.Equal(["film"], result.EntityTypes);
    }

    [Fact]
    public async Task UpdateAsync_WhenSeveralEntityTypes_ThenShouldAcceptEachType()
    {
        var existing = new ListDbo
        {
            Id = "list1",
            OwnerId = "user1",
            RecordType = ListRecordTypes.List,
            Name = "Marvel",
            Visibility = ListVisibility.Private,
            Configuration = new ListConfigurationDbo { EntityType = "film" },
            ViewSettings = new ListViewSettingsDbo(),
            Added = DateTime.UtcNow,
            AddedByUserId = "user1"
        };

        _repository
            .Setup(repository => repository.GetByIdAsync("user1", "list1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository
            .Setup(repository => repository.UpdateAsync(It.IsAny<ListDbo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListDbo list, CancellationToken _) => list);

        var result = await CreateService().UpdateAsync(
            "user1",
            "list1",
            new UpdateListRequest { EntityTypes = ["Film", "tv", "TV"] });

        Assert.Null(result.EntityType);
        Assert.Equal(["film", "tv"], result.EntityTypes);
        _repository.Verify(
            repository => repository.UpdateAsync(
                It.Is<ListDbo>(list =>
                    list.Configuration.EntityType == null
                    && list.Configuration.EntityTypes.Count == 2
                    && list.Configuration.EntityTypes[0] == "film"
                    && list.Configuration.EntityTypes[1] == "tv"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
