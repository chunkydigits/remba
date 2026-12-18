using System.ComponentModel.DataAnnotations;

namespace Remba.Model.Lists;

public class CreateListRequest
{
    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(2000)]
    public string? ReferralLink { get; set; }

    [MaxLength(40)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Types this list accepts. When set, replaces <see cref="EntityType"/>.
    /// </summary>
    public List<string>? EntityTypes { get; set; }

    [MaxLength(20)]
    public string? Visibility { get; set; }
}

public class UpdateListRequest
{
    [MaxLength(120)]
    public string? Name { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// When provided, replaces the collection referral link. Empty string clears it.
    /// </summary>
    [MaxLength(2000)]
    public string? ReferralLink { get; set; }

    [MaxLength(40)]
    public string? EntityType { get; set; }

    /// <summary>
    /// When set, replaces the types this list accepts. An empty list clears them.
    /// </summary>
    public List<string>? EntityTypes { get; set; }

    [MaxLength(20)]
    public string? Visibility { get; set; }

    /// <summary>
    /// When provided, replaces the list's custom entry properties.
    /// </summary>
    public List<ListAttributeDefinitionRequest>? Attributes { get; set; }

    /// <summary>
    /// When provided, replaces list-level external links. An empty list clears them.
    /// </summary>
    public List<ExternalLinkRequest>? ExternalLinks { get; set; }
}

public class ListAttributeDefinitionRequest
{
    [MaxLength(80)]
    public string? Key { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(20)]
    public string Type { get; set; } = ListAttributeTypes.Text;

    public bool IsPublic { get; set; }
}

public class ExternalLinkRequest
{
    [Required]
    [MaxLength(2000)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Title { get; set; }

    [MaxLength(40)]
    public string? Platform { get; set; }
}

public class CopyPublicListRequest
{
    [Required]
    [MaxLength(40)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string ListId { get; set; } = string.Empty;
}

public class UpdateListViewSettingsRequest
{
    [MaxLength(40)]
    public string? SortBy { get; set; }

    [MaxLength(20)]
    public string? SortDirection { get; set; }

    [MaxLength(20)]
    public string? ViewMode { get; set; }

    public List<string>? VisibleFields { get; set; }

    /// <summary>
    /// When provided, replaces the built-in fields shown on the public list.
    /// </summary>
    public List<string>? PublicFields { get; set; }
}
