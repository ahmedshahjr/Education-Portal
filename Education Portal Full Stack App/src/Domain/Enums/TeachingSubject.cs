namespace EducationPortal.Domain.Enums;

/// <summary>
/// A subject a teacher can specialise in (EDP-52): a fixed catalogue, so every school reports the same subjects. Stored as its number
/// and sent over the API by name (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum TeachingSubject
{
    Mathematics = 1,
    English = 2,
    Urdu = 3,
    Arabic = 4,
    IslamicStudies = 5,
    Science = 6,
    Physics = 7,
    Chemistry = 8,
    Biology = 9,
    ComputerScience = 10,
    SocialStudies = 11,
    Geography = 12,
    History = 13,
    Art = 14,
    Music = 15,
    PhysicalEducation = 16,
}
