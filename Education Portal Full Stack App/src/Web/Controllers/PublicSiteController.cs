using EducationPortal.Application.Common.Security;
using EducationPortal.Application.PublicSite.Commands.SubmitPublicEnquiry;
using EducationPortal.Application.PublicSite.Common;
using EducationPortal.Application.PublicSite.Queries.GetPublicSite;
using EducationPortal.Application.PublicSite.Queries.GetPublicSitePhoto;
using EducationPortal.Web.Filters;
using EducationPortal.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPortal.Web.Controllers;

/// <summary>
/// The school's public microsite and its "Apply now" form, on the school's own domain. Anonymous by design: a visitor needs
/// no account. Nothing is returned for a school that has not published, and the school is always the one on the host.
/// </summary>
[Route("api/PublicSite")]
public class PublicSiteController(
    IRequestRules rules,
    GetPublicSiteQueryHandler getSite,
    GetPublicSitePhotoQueryHandler getPhoto,
    SubmitPublicEnquiryCommandHandler submitEnquiry) : ApiControllerBase
{
    [HttpGet]
    // compliance-exception: SEC-AUTHN-01 the public microsite is open to visitors; it returns only what the school published
    [AllowAnonymous]
    [ProducesResponseType(typeof(PublicSiteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(void), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get the school's public microsite")]
    [EndpointDescription("Returns the published page of the school on the request's domain: its text, campuses, curricula, facilities and open classes. Returns 404 when the page is not published.")]
    public async Task<ActionResult<PublicSiteDto>> GetPublicSite(CancellationToken cancellationToken)
    {
        var query = new GetPublicSiteQuery();
        await rules.CheckAsync(query, cancellationToken);

        var site = await getSite.Handle(query, cancellationToken);
        return site is null ? NotFound() : Ok(site);
    }

    [HttpGet("photos/{id:guid}")]
    // compliance-exception: SEC-AUTHN-01 the gallery of the public page is open to visitors; only photos of a published page are served
    [AllowAnonymous]
    [ProducesResponseType(typeof(void), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(void), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a photo of the school's public page")]
    [EndpointDescription("Returns the image of a gallery photo of the school on the request's domain, with an ETag for its version. Returns 404 when the page is not published or the photo is not the school's.")]
    public async Task<IActionResult> GetPublicPhoto(Guid id, CancellationToken cancellationToken)
    {
        var photo = await getPhoto.Handle(new GetPublicSitePhotoQuery { PhotoId = id }, cancellationToken);
        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers.ETag = $"\"{photo.Version}\"";
        return File(photo.Content, photo.ContentType);
    }

    [HttpPost("enquiries")]
    // compliance-exception: SEC-AUTHN-01 a visitor applies before having an account; the form only records an enquiry with consent
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicEnquiry)]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [EndpointSummary("Apply now on a school's public page")]
    [EndpointDescription("Records an online enquiry for a campus of the school on the request's domain, with the visitor's consent. Returns the enquiry's reference. Refused while the school's page is not published.")]
    public async Task<ActionResult<Guid>> SubmitEnquiry(SubmitPublicEnquiryCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await submitEnquiry.Handle(command, cancellationToken));
    }
}
