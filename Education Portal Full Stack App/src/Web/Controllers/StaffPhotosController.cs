using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Commands.DeleteStaffPhoto;
using EducationPortal.Application.StaffProfiles.Commands.UploadStaffPhoto;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffPhoto;
using EducationPortal.Domain.Entities;
using Microsoft.AspNetCore.Http;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>A staff member's profile photo (EDP-52).</summary>
[Route("api/StaffProfiles/{id:guid}/photo")]
public class StaffPhotosController(
    IRequestRules rules,
    GetStaffPhotoQueryHandler getPhoto,
    UploadStaffPhotoCommandHandler uploadPhoto,
    DeleteStaffPhotoCommandHandler deletePhoto) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(void), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a staff member's photo")]
    [EndpointDescription("Returns the image with its checked content type. Needs the HR & Payroll module and the View right on the member's campus.")]
    public async Task<IActionResult> GetStaffPhoto(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetStaffPhotoQuery { Id = id };
        await rules.CheckAsync(query, cancellationToken);
        var photo = await getPhoto.Handle(query, cancellationToken);
        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers.ETag = $"\"{photo.Version}\"";
        return File(photo.Content, photo.ContentType);
    }

    [HttpPut]
    [Consumes("multipart/form-data")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [RequestSizeLimit(StaffPhoto.MaxBytes + SchoolPhotoForm.EnvelopeAllowance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Set a staff member's photo")]
    [EndpointDescription("Stores a PNG, JPEG or WebP of at most 2 MB, replacing any earlier photo. Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<IActionResult> UploadStaffPhoto(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        var command = new UploadStaffPhotoCommand
        {
            Id = id,
            Content = await SchoolPhotoForm.ReadAsync(file, cancellationToken) ?? [],
        };
        await rules.CheckAsync(command, cancellationToken);
        await uploadPhoto.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Remove a staff member's photo")]
    [EndpointDescription("Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<IActionResult> DeleteStaffPhoto(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteStaffPhotoCommand { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await deletePhoto.Handle(command, cancellationToken);
        return NoContent();
    }
}
