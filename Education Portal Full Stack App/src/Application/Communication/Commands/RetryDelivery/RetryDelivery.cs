using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Commands.RetryDelivery;

/// <summary>Puts a dead-lettered message back in the queue so the dispatcher tries it again. Needs the Parent communication module and the Edit right.</summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Edit)]
public record RetryDeliveryCommand
{
    public Guid Id { get; init; }
}

public class RetryDeliveryCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RetryDeliveryCommandHandler(IApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    /// <summary>Requeues the message. Another school's message is not found; a message that is not a dead letter is refused.</summary>
    public async Task Handle(RetryDeliveryCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.OutboxMessages.ResolveIdAsync(request.Id, cancellationToken);
        var message = await _context.OutboxMessages.SingleAsync(m => m.Id == id, cancellationToken);

        if (message.Status != OutboxStatus.DeadLetter)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(RetryDeliveryCommand.Id), "Only a dead letter can be retried.")]);
        }

        message.Requeue(_timeProvider.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
