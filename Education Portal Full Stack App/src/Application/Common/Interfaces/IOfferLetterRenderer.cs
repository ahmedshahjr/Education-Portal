using EducationPortal.Application.Admissions.Queries.GetOfferLetter;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Turns an admission offer letter into a PDF document. Implemented in Infrastructure.</summary>
public interface IOfferLetterRenderer
{
    byte[] Render(OfferLetterDto letter);
}
