using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace EducationPortal.Infrastructure.Identity;

/// <summary>Reads the scheme and host of the current request (see <see cref="IRequestOrigin"/>).</summary>
internal sealed class RequestOrigin(IHttpContextAccessor httpContextAccessor) : IRequestOrigin
{
    public string Origin
    {
        get
        {
            var request = httpContextAccessor.HttpContext?.Request
                ?? throw new InvalidOperationException("There is no request to take the address from.");

            return $"{request.Scheme}://{request.Host.Value}";
        }
    }
}
