using Microsoft.AspNetCore.Http;

namespace EducationPortal.Web.Controllers;

/// <summary>The form a student posts to hand in a homework file (EDP-61). The file is checked on the server.</summary>
public sealed class HomeworkFileForm
{
    public IFormFile? File { get; init; }
}
