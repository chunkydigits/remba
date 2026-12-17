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
                .Select(list => new PublicListSummaryDto
                {
                    Id = list.Id,
                    Name = list.Name,
                    Description = list.Description,
                    EntityType = list.Configuration?.EntityType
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

        var entries = await _entryRepository
            .GetByListAsync(user.Id, list.Id, includeDeleted: false, cancellationToken)
            .ConfigureAwait(false);

        return new PublicListDto
        {
            Id = list.Id,
            Name = list.Name,
            Description = list.Description,
            EntityType = list.Configuration?.EntityType,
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
                .Select(entry => MapEntry(entry, publicFields, publicAttributeKeys))
                .ToList()
        };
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

    private static PublicEntryDto MapEntry(
        EntryDbo entry,
        HashSet<string> publicFields,
        HashSet<string> publicAttributeKeys)
    {
        return new PublicEntryDto
        {
            Id = entry.Id,
            EntityId = entry.EntityId,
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
