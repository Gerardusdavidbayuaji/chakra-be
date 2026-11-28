using MediatR;
using Microsoft.EntityFrameworkCore;
using Chakra.Application.Common;
using Chakra.Domain.Entities.Enums;
using Chakra.Domain.Events;

namespace Chakra.Application.Features.Premium.Events.PremiumCancelled;

internal sealed class PremiumCancelledEventHandler : INotificationHandler<PremiumCancelledEvent>
{
    private readonly IApplicationDbContext _context;

    public PremiumCancelledEventHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(PremiumCancelledEvent notification, CancellationToken cancellationToken)
    {
        var pending = await _context.PaymentTransactions
            .Where(t => t.PremiumId == notification.PremiumId && t.Status == PaymentTransactionStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var transaction in pending)
        {
            if (transaction.Status != PaymentTransactionStatus.Pending || transaction.ExpireRequested)
                continue;

            transaction.RequestExpire();
        }
    }
}
