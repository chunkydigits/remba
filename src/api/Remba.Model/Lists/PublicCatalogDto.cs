using Remba.Model.Users;

namespace Remba.Model.Lists;

public class PublicProfileDto
{
    public string Username { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    public string Image { get; set; } = string.Empty;

    public List<SocialProfileDto> SocialProfiles { get; set; } = [];

    public List<PublicListSummaryDto> Lists { get; set; } = [];
}

public class PublicListSummaryDto
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public List<string> EntityTypes { get; set; } = [];
}

public class PublicListDto
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public List<string> EntityTypes { get; set; } = [];

    public string OwnerUsername { get; set; } = string.Empty;

    public string OwnerDisplayName { get; set; } = string.Empty;

    public bool OwnerProfilePublic { get; set; }

    public string? ReferralLink { get; set; }

    public List<ExternalLinkDto> ExternalLinks { get; set; } = [];

    public List<PublicAttributeDto> Attributes { get; set; } = [];

    public List<PublicEntryDto> Entries { get; set; } = [];
}

public class PublicAttributeDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = ListAttributeTypes.Text;
}

public class PublicEntryDto
{
    public string Id { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? IdentifierType { get; set; }

    public string? IdentifierValue { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public string? Link { get; set; }

    public string? Author { get; set; }

    public string? Director { get; set; }

    public string? Actors { get; set; }

    public string? Genre { get; set; }

    public string? Themes { get; set; }

    public Dictionary<string, object?> Attributes { get; set; } = new(StringComparer.Ordinal);

    public int Order { get; set; }
}
