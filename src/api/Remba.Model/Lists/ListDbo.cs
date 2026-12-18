using System.Text.Json.Serialization;

namespace Remba.Model.Lists;

public class ListDbo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("recordType")]
    public string RecordType { get; set; } = ListRecordTypes.List;

    [JsonPropertyName("ownerId")]
    public string OwnerId { get; set; } = string.Empty;

    [JsonPropertyName("visibility")]
    public string Visibility { get; set; } = ListVisibility.Private;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Page or source that inspired this collection (e.g. plugin referral URL).
    /// </summary>
    [JsonPropertyName("referralLink")]
    public string? ReferralLink { get; set; }

    /// <summary>
    /// Source public list when this list was created as a copy. Not returned by the API.
    /// </summary>
    [JsonPropertyName("copiedFromListId")]
    public string? CopiedFromListId { get; set; }

    /// <summary>
    /// Where this list was copied from. Stored for reference and not returned by the API.
    /// </summary>
    [JsonPropertyName("copySourceNote")]
    public string? CopySourceNote { get; set; }

    [JsonPropertyName("configuration")]
    public ListConfigurationDbo Configuration { get; set; } = new();

    [JsonPropertyName("viewSettings")]
    public ListViewSettingsDbo ViewSettings { get; set; } = new();

    [JsonPropertyName("externalLinks")]
    public List<ExternalLinkDbo> ExternalLinks { get; set; } = [];

    [JsonPropertyName("added")]
    public DateTime Added { get; set; }

    [JsonPropertyName("addedByUserId")]
    public string AddedByUserId { get; set; } = string.Empty;

    [JsonPropertyName("edited")]
    public DateTime? Edited { get; set; }

    [JsonPropertyName("changedByUserId")]
    public string? ChangedByUserId { get; set; }
}

public class ListConfigurationDbo
{
    /// <summary>
    /// Primary type when the list accepts exactly one. Null when it accepts several or none.
    /// Kept so existing documents and clients still round-trip a single type.
    /// </summary>
    [JsonPropertyName("entityType")]
    public string? EntityType { get; set; }

    /// <summary>
    /// Types an item on this list may be. Empty falls back to <see cref="EntityType"/>.
    /// </summary>
    [JsonPropertyName("entityTypes")]
    public List<string> EntityTypes { get; set; } = [];

    [JsonPropertyName("attributes")]
    public List<ListAttributeDefinitionDbo> Attributes { get; set; } = [];
}

public class ListAttributeDefinitionDbo
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = ListAttributeTypes.Text;

    /// <summary>
    /// When true, this entry attribute may appear on the public list. Personal by default.
    /// </summary>
    [JsonPropertyName("isPublic")]
    public bool IsPublic { get; set; }

    [JsonPropertyName("scope")]
    public string Scope { get; set; } = "entry";
}

public class ListViewSettingsDbo
{
    [JsonPropertyName("sortBy")]
    public string SortBy { get; set; } = "manual";

    [JsonPropertyName("sortDirection")]
    public string SortDirection { get; set; } = ListSortDirections.Ascending;

    [JsonPropertyName("viewMode")]
    public string ViewMode { get; set; } = ListViewModes.List;

    [JsonPropertyName("visibleFields")]
    public List<string> VisibleFields { get; set; } = [];

    /// <summary>
    /// Built-in entry fields the owner has approved for the public list.
    /// Name and image are always public. Personal flags are never included.
    /// </summary>
    [JsonPropertyName("publicFields")]
    public List<string> PublicFields { get; set; } = [];
}

public class ExternalLinkDbo
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("platform")]
    public string? Platform { get; set; }
}
