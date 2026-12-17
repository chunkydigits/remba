using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Remba.Model.Lists;
using Remba.Service.Lists;

namespace Remba.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/profiles")]
public class PublicCatalogController : ControllerBase
{
    private readonly IPublicCatalogService _publicCatalogService;
    private readonly ILogger<PublicCatalogController> _logger;

    public PublicCatalogController(
        IPublicCatalogService publicCatalogService,
        ILogger<PublicCatalogController> logger)
    {
        _publicCatalogService = publicCatalogService;
        _logger = logger;
    }

    /// <summary>
    /// Public profile and the owner's public lists. Private profiles are not found.
    /// </summary>
    [HttpGet("{username}")]
    [ProducesResponseType(typeof(PublicProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile(string username, CancellationToken cancellationToken)
    {
        try
        {
            var profile = await _publicCatalogService.GetProfileAsync(username, cancellationToken);
            return profile is null
                ? NotFound(new { message = "Profile was not found." })
                : Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load public profile {Username}", username);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Unable to load profile." });
        }
    }

    /// <summary>
    /// One public list. Personal entry fields stay on the owner's copy.
    /// </summary>
    [HttpGet("{username}/lists/{listId}")]
    [ProducesResponseType(typeof(PublicListDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetList(string username, string listId, CancellationToken cancellationToken)
    {
        try
        {
            var list = await _publicCatalogService.GetListAsync(username, listId, cancellationToken);
            return list is null
                ? NotFound(new { message = "List was not found." })
                : Ok(list);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load public list {ListId} for {Username}", listId, username);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Unable to load list." });
        }
    }
}
