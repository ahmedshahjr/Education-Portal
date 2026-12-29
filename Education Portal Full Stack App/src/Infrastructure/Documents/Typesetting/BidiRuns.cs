namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Splits one line of text into runs in the order they are drawn from left to right, so right-to-left script is laid out
/// correctly next to numbers and Latin names. This follows the Unicode bidirectional algorithm in a simplified form: a line's
/// direction is the first strong character's (Arabic and Urdu letters are right-to-left, letters and digits left-to-right), a
/// neutral (space, punctuation) takes the direction of the text on both sides when they agree and the line's direction otherwise,
/// and digits keep their order. Nested embeddings and explicit formatting characters are not handled.
/// </summary>
public static class BidiRuns
{
    /// <summary>One run of text. <see cref="RightToLeft"/> says whether its glyphs are shaped and drawn right to left.</summary>
    public readonly record struct Run(string Text, bool RightToLeft);

    private enum Direction
    {
        Neutral = 0,
        LeftToRight = 1,
        RightToLeft = 2,
    }

    /// <summary>True when the line reads right to left, that is when its first strong character is Arabic or Urdu script.</summary>
    public static bool IsRightToLeft(string text)
    {
        foreach (var character in text)
        {
            var direction = Classify(character);
            if (direction != Direction.Neutral)
            {
                return direction == Direction.RightToLeft;
            }
        }

        return false;
    }

    /// <summary>Returns the runs of <paramref name="text"/> in the order they appear on the page, left to right.</summary>
    public static IReadOnlyList<Run> VisualRuns(string text) => VisualRuns(text, IsRightToLeft(text));

    /// <summary>The runs of a line whose direction is given by the document, not by its first strong character.</summary>
    public static IReadOnlyList<Run> VisualRuns(string text, bool lineIsRightToLeft)
    {
        if (text.Length == 0)
        {
            return [];
        }

        var resolved = ResolveDirections(text, lineIsRightToLeft);

        var runs = new List<Run>();
        var start = 0;
        for (var index = 1; index <= text.Length; index++)
        {
            if (index == text.Length || resolved[index] != resolved[start])
            {
                runs.Add(new Run(text[start..index], resolved[start] == Direction.RightToLeft));
                start = index;
            }
        }

        // A right-to-left line is read from the right, so its runs are placed in reverse order.
        if (lineIsRightToLeft)
        {
            runs.Reverse();
        }

        return runs;
    }

    private static Direction[] ResolveDirections(string text, bool lineIsRightToLeft)
    {
        var lineDirection = lineIsRightToLeft ? Direction.RightToLeft : Direction.LeftToRight;
        var directions = text.Select(Classify).ToArray();

        // A neutral takes the direction of the strong text on both sides when they agree; otherwise the line's direction.
        for (var index = 0; index < directions.Length; index++)
        {
            if (directions[index] != Direction.Neutral)
            {
                continue;
            }

            var before = PreviousStrong(directions, index) ?? lineDirection;
            var after = NextStrong(directions, index) ?? lineDirection;
            directions[index] = before == after ? before : lineDirection;
        }

        return directions;
    }

    private static Direction? PreviousStrong(Direction[] directions, int index)
    {
        for (var i = index - 1; i >= 0; i--)
        {
            if (directions[i] != Direction.Neutral)
            {
                return directions[i];
            }
        }

        return null;
    }

    private static Direction? NextStrong(Direction[] directions, int index)
    {
        for (var i = index + 1; i < directions.Length; i++)
        {
            if (directions[i] != Direction.Neutral)
            {
                return directions[i];
            }
        }

        return null;
    }

    private static Direction Classify(char character)
    {
        if (IsRightToLeftLetter(character))
        {
            return Direction.RightToLeft;
        }

        // Digits are weak in the standard, but they keep their order inside either line direction, so they count as left-to-right.
        return char.IsLetterOrDigit(character) ? Direction.LeftToRight : Direction.Neutral;
    }

    private static bool IsRightToLeftLetter(char character) =>
        character is (>= '\u0590' and <= '\u08FF') or (>= '\uFB1D' and <= '\uFDFF') or (>= '\uFE70' and <= '\uFEFF');
}
