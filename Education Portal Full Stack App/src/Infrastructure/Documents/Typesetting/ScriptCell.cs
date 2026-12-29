namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>One text of a row, placed between <see cref="Left"/> and <see cref="Left"/> plus <see cref="Width"/> (points from the page's left edge).</summary>
internal readonly record struct ScriptCell(string Text, float Left, float Width, bool AlignRight = false);
