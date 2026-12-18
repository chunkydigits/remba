using System.Text.Json;
using Remba.Model.Lists;
using Remba.Model.Users;
using Remba.Repository.Lists;
using Remba.Service.Users;
using Remba.Utility;

namespace Remba.Service.Lists;

public class PublicCatalogService : IPublicCatalogService
{
    private readonly IUserService _userService;
    private readonly IListRepository _listRepository;
    private readonly IEntryRepository _entryRepository;

    public PublicCatalogService(
        IUserService userService,
        IListRepository listRepository,
        IEntryRepository entryRepository)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _listRepository = listRepository ?? throw new ArgumentNullException(nameof(listRepository));
        _entryRepository = entryRepository ?? throw new ArgumentNullException(nameof(entryRepository));
    }

    public async Task<PublicProfileDto?> GetProfileAsync(string username, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(username, cancellationToken).ConfigureAwait(false);
        if (user is null || !IsPublicProfile(user))
        {
            return null;
        }

        var lists = await _listRepository.GetByOwnerAsync(user.Id, cancellationToken).ConfigureAwait(false);

        return new PublicProfileDto
        {
            Username = user.Username,
            DisplayName = user.DisplayName,
            Bio = user.Profile?.Bio ?? string.Empty,
            Image = user.Profile?.Image ?? string.Empty,
            SocialProfiles = user.SocialProfiles ?? [],
            Lists = lists
                .Where(IsPublicList)
                .OrderBy(list => list.Name, StringComparer.OrdinalIgnoreCase)
                .Select(list =>
                {
                    var (entityType, entityTypes) = DescribeEntityTypes(list.Configuration);
                    return new PublicListSummaryDto
                    {
                        Id = list.Id,
                        Name = list.Name,
                        Description = list.Description,
                        EntityType = entityType,
                        EntityTypes = entityTypes
                    };
                })
                .ToList()
        };
    }

    public async Task<PublicListDto?> GetListAsync(
        string username,
        string listId,
        CancellationToken cancellationToken = default)
    {
        if (StringUtilities.IsNullOrWhiteSpace(listId))
        {
            return null;
        }

        var user = await FindUserAsync(username, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return null;
        }

        var list = await _listRepository
            .GetByIdAsync(user.Id, listId.Trim(), cancellationToken)
            .ConfigureAwait(false);
        if (list is null || !IsPublicList(list) || !string.Equals(list.OwnerId, user.Id, StringComparison.Ordinal))
        {
            return null;
        }

        var publicFields = new HashSet<string>(
            list.ViewSettings?.PublicFields ?? [],
            StringComparer.OrdinalIgnoreCase);
        var publicAttributes = (list.Configuration?.Attributes ?? [])
            .Where(attribute => attribute.IsPublic && !string.IsNullOrWhiteSpace(attribute.Key))
            .ToList();
        var publicAttributeKeys = new HashSet<string>(
            publicAttributes.Select(attribute => attribute.Key),
            StringComparer.OrdinalIgnoreCase);
        var (entityType, entityTypes) = DescribeEntityTypes(list.Configuration);
        var singleType = entityTypes.Count == 1 ? entityTypes[0] : null;

        var entries = await _entryRepository
            .GetByListAsync(user.Id, list.Id, includeDeleted: false, cancellationToken)
            .ConfigureAwait(false);

        return new PublicListDto
        {
            Id = list.Id,
            Name = list.Name,
            Description = list.Description,
            EntityType = entityType,
            EntityTypes = entityTypes,
            OwnerUsername = user.Username,
            OwnerDisplayName = user.DisplayName,
            OwnerProfilePublic = IsPublicProfile(user),
            ReferralLink = list.ReferralLink,
            ExternalLinks = (list.ExternalLinks ?? [])
                .Where(link => !string.IsNullOrWhiteSpace(link.Url))
                .Select(link => new ExternalLinkDto
                {
                    Url = link.Url,
                    Title = link.Title,
                    Platform = link.Platform
                })
                .ToList(),
            Attributes = publicAttributes
                .Select(attribute => new PublicAttributeDto
                {
                    Key = attribute.Key,
                    Name = attribute.Name,
                    Type = attribute.Type
                })
                .ToList(),
            Entries = entries
                .OrderBy(entry => entry.Order)
                .Select(entry => MapEntry(entry, publicFields, publicAttributeKeys, singleType))
                .ToList()
        };
    }

    public async Task<ListDto?> CopyListAsync(
        string copierUserId,
        string username,
        string listId,
        CancellationToken cancellationToken = default)
    {
        if (StringUtilities.IsNullOrWhiteSpace(copierUserId))
        {
            throw new ArgumentException("User id is required.", nameof(copierUserId));
        }

        var snapshot = await GetListAsync(username, listId, cancellationToken).ConfigureAwait(false);
        if (snapshot is null)
        {
            return null;
        }

        var sourceUser = await FindUserAsync(username, cancellationToken).ConfigureAwait(false);
        var source = sourceUser is null
            ? null
            : await _listRepository
                .GetByIdAsync(sourceUser.Id, snapshot.Id, cancellationToken)
                .ConfigureAwait(false);
        if (source is null || sourceUser is null || !IsPublicList(source))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var copyId = Guid.NewGuid().ToString("N");
        var listNote = $"Copied from @{sourceUser.Username} list {source.Id}.";
        var copier = await _userService.GetByIdAsync(copierUserId, cancellationToken).ConfigureAwait(false);

        var created = await _listRepository
            .CreateAsync(
                new ListDbo
                {
                    Id = copyId,
                    RecordType = ListRecordTypes.List,
                    OwnerId = copierUserId,
                    Visibility = ListVisibility.Private,
                    Name = source.Name,
                    Description = source.Description,
                    ReferralLink = source.ReferralLink,
                    CopiedFromListId = source.Id,
                    CopySourceNote = listNote,
                    Configuration = new ListConfigurationDbo
                    {
                        EntityType = DescribeEntityTypes(source.Configuration).Primary,
                        EntityTypes = DescribeEntityTypes(source.Configuration).All,
                        Attributes = (source.Configuration?.Attributes ?? [])
                            .Where(attribute => attribute.IsPublic && !string.IsNullOrWhiteSpace(attribute.Key))
                            .Select(attribute => new ListAttributeDefinitionDbo
                            {
                                Key = attribute.Key,
                                Name = attribute.Name,
                                Description = attribute.Description,
                                Type = attribute.Type,
                                IsPublic = false,
                                Scope = string.IsNullOrWhiteSpace(attribute.Scope) ? "entry" : attribute.Scope
                            })
                            .ToList()
                    },
                    ViewSettings = new ListViewSettingsDbo
                    {
                        SortBy = "manual",
                        SortDirection = ListSortDirections.Ascending,
                        ViewMode = ListViewModes.List,
                        VisibleFields = VisibleFieldsForCopy(snapshot),
                        PublicFields = []
                    },
                    ExternalLinks = (source.ExternalLinks ?? [])
                        .Where(link => !string.IsNullOrWhiteSpace(link.Url))
                        .Select(link => new ExternalLinkDbo
                        {
                            Url = link.Url,
                            Title = link.Title,
                            Platform = link.Platform
                        })
                        .ToList(),
                    Added = now,
                    AddedByUserId = copierUserId,
                    Edited = null,
                    ChangedByUserId = null
                },
                cancellationToken)
            .ConfigureAwait(false);

        var order = 0;
        foreach (var entry in snapshot.Entries.OrderBy(item => item.Order))
        {
            await _entryRepository
                .CreateAsync(
                    new EntryDbo
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        RecordType = ListRecordTypes.Entry,
                        ListId = created.Id,
                        OwnerId = copierUserId,
                        EntityId = entry.EntityId,
                        EntityType = entry.EntityType,
                        IdentifierType = entry.IdentifierType,
                        IdentifierValue = entry.IdentifierValue,
                        Name = entry.Name,
                        Link = entry.Link,
                        ImageUrl = entry.ImageUrl,
                        Author = entry.Author,
                        Director = entry.Director,
                        Actors = entry.Actors,
                        Genre = entry.Genre,
                        Themes = entry.Themes,
                        Order = order,
                        CopySourceNote = $"Copied from @{sourceUser.Username} list {source.Id} item {entry.Id}.",
                        Attributes = CopyAttributes(entry.Attributes),
                        Added = now,
                        AddedByUserId = copierUserId,
                        AddedByUsername = copier?.Username,
                        AddedByDisplayName = copier?.DisplayName,
                        Edited = null,
                        Deleted = null,
                        DeletedByUserId = null
                    },
                    cancellationToken)
                .ConfigureAwait(false);
            order++;
        }

        return new ListDto
        {
            Id = created.Id,
            OwnerId = created.OwnerId,
            Visibility = created.Visibility,
            Name = created.Name,
            Description = created.Description,
            ReferralLink = created.ReferralLink,
            EntityType = created.Configuration?.EntityType,
            EntityTypes = created.Configuration?.EntityTypes ?? [],
            Attributes = (created.Configuration?.Attributes ?? [])
                .Select(attribute => new ListAttributeDefinitionDto
                {
                    Key = attribute.Key,
                    Name = attribute.Name,
                    Description = attribute.Description,
                    Type = attribute.Type,
                    IsPublic = attribute.IsPublic,
                    Scope = attribute.Scope
                })
                .ToList(),
            ExternalLinks = (created.ExternalLinks ?? [])
                .Select(link => new ExternalLinkDto
                {
                    Url = link.Url,
                    Title = link.Title,
                    Platform = link.Platform
                })
                .ToList(),
            ViewSettings = new ListViewSettingsDto
            {
                SortBy = created.ViewSettings.SortBy,
                SortDirection = created.ViewSettings.SortDirection,
                ViewMode = created.ViewSettings.ViewMode,
                VisibleFields = [.. created.ViewSettings.VisibleFields],
                PublicFields = []
            },
            MyRole = ListShareRoles.Owner,
            IsOwned = true,
            IsCopy = true,
            Added = created.Added,
            Edited = created.Edited
        };
    }

    private static List<string> VisibleFieldsForCopy(PublicListDto snapshot)
    {
        var fields = new List<string> { "name" };
        AddIfPresent(fields, "author", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Author)));
        AddIfPresent(fields, "director", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Director)));
        AddIfPresent(fields, "actors", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Actors)));
        AddIfPresent(fields, "genre", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Genre)));
        AddIfPresent(fields, "themes", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Themes)));
        AddIfPresent(fields, "link", snapshot.Entries.Any(entry => !string.IsNullOrWhiteSpace(entry.Link)));
        foreach (var attribute in snapshot.Attributes)
        {
            if (!string.IsNullOrWhiteSpace(attribute.Key)
                && !fields.Contains(attribute.Key, StringComparer.OrdinalIgnoreCase))
            {
                fields.Add(attribute.Key);
            }
        }

        return fields;
    }

    private static void AddIfPresent(List<string> fields, string key, bool present)
    {
        if (present)
        {
            fields.Add(key);
        }
    }

    private static Dictionary<string, JsonElement> CopyAttributes(Dictionary<string, object?>? source)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (source is null)
        {
            return result;
        }

        foreach (var pair in source)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null)
            {
                continue;
            }

            result[pair.Key] = JsonSerializer.SerializeToElement(pair.Value);
        }

        return result;
    }

    private async Task<UserDto?> FindUserAsync(string username, CancellationToken cancellationToken)
    {
        var normalised = StringUtilities.NormalizeWhitespace(username).TrimStart('@');
        if (string.IsNullOrWhiteSpace(normalised))
        {
            return null;
        }

        return await _userService.GetByUsernameAsync(normalised, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsPublicProfile(UserDto user) =>
        string.Equals(user.Profile?.Visibility, ProfileVisibility.Public, StringComparison.OrdinalIgnoreCase);

    private static bool IsPublicList(ListDbo list) =>
        string.Equals(list.Visibility, ListVisibility.Public, StringComparison.OrdinalIgnoreCase);

    private static (string? Primary, List<string> All) DescribeEntityTypes(ListConfigurationDbo? configuration)
    {
        var all = ListEntityTypeRules.Resolve(configuration).ToList();
        return (all.Count == 1 ? all[0] : null, all);
    }

    private static PublicEntryDto MapEntry(
        EntryDbo entry,
        HashSet<string> publicFields,
        HashSet<string> publicAttributeKeys,
        string? singleListType)
    {
        return new PublicEntryDto
        {
            Id = entry.Id,
            EntityId = entry.EntityId,
            EntityType = ListEntityTypeRules.Normalise(entry.EntityType, throwOnInvalid: false) ?? singleListType,
            IdentifierType = entry.IdentifierType,
            IdentifierValue = entry.IdentifierValue,
            Name = entry.Name,
            ImageUrl = FlagUrlUtilities.Normalise(entry.ImageUrl),
            Link = Field(publicFields, PublicEntryFields.Link, entry.Link),
            Author = Field(publicFields, PublicEntryFields.Author, entry.Author),
            Director = Field(publicFields, PublicEntryFields.Director, entry.Director),
            Actors = Field(publicFields, PublicEntryFields.Actors, entry.Actors),
            Genre = Field(publicFields, PublicEntryFields.Genre, entry.Genre),
            Themes = Field(publicFields, PublicEntryFields.Themes, entry.Themes),
            Attributes = MapPublicAttributes(entry.Attributes, publicAttributeKeys),
            Order = entry.Order
        };
    }

    private static string? Field(HashSet<string> publicFields, string key, string? value)
    {
        if (!publicFields.Contains(key) || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static Dictionary<string, object?> MapPublicAttributes(
        Dictionary<string, JsonElement>? source,
        HashSet<string> publicAttributeKeys)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (source is null || source.Count == 0)
        {
            return result;
        }

        foreach (var pair in source)
        {
            if (!publicAttributeKeys.Contains(pair.Key))
            {
                continue;
            }

            result[pair.Key] = pair.Value.ValueKind switch
            {
                JsonValueKind.String => pair.Value.GetString(),
                JsonValueKind.Number => pair.Value.TryGetInt64(out var longValue)
                    ? longValue
                    : pair.Value.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                JsonValueKind.Undefined => null,
                _ => pair.Value.GetRawText()
            };
        }

        return result;
    }
}
