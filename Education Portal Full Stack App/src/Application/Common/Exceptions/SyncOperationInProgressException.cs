namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// Another request applied the same offline operation at the same moment, so this one could not record it (EDP-69). The
/// operation was not applied twice: the whole batch is refused with 409 Conflict and the code <see cref="ErrorCode"/>, and the
/// client sends the batch again. Operations of the batch that were already decided are answered as replays on the retry.
/// </summary>
public class SyncOperationInProgressException : Exception
{
    public const string ErrorCode = "SYNC_OPERATION_IN_PROGRESS";

    public SyncOperationInProgressException()
        : base("The operation is being applied by another request. Send the batch again.")
    {
    }
}
