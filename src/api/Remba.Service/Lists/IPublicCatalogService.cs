using Remba.Model.Lists;

namespace Remba.Service.Lists;

public interface IPublicCatalogService
{
    /// <summary>
    /// Returns a public profile and its public lists. Null when the user is missing or the profile is private.
    /// </summary>
    Task<PublicProfileDto?> GetProfileAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns one public list for a username. Null when the user, list, or public visibility is missing.
    /// A public list is readable even when the owner's profile is private.
    /// </summary>
    Task<PublicListDto?> GetListAsync(string username, string listId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a public list into a private list for <paramref name="copierUserId"/>.
    /// Null when the public list does not exist. The copy cannot be published.
    /// </summary>
    Task<ListDto?> CopyListAsync(
        string copierUserId,
        string username,
        string listId,
        CancellationToken cancellationToken = default);
}
