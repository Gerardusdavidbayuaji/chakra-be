using Microsoft.EntityFrameworkCore;
using Gridify;
using MediatR;
using Chakra.Application.Common;
using Chakra.Application.Features.Payments.Dtos;
using Chakra.Application.Mappers;
using Chakra.Domain.Entities.Enums;

namespace Chakra.Application.Features.Payments.Queries.GetUnappliedPayments;

internal sealed class GetUnappliedPaymentsQueryHandler
    : IRequestHandler<GetUnappliedPaymentsQuery, Result<PaginatedResult<UnappliedPaymentDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetUnappliedPaymentsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PaginatedResult<UnappliedPaymentDto>>> Handle(
        GetUnappliedPaymentsQuery request, CancellationToken cancellationToken)
    {
        var gridifyQuery = request.ToGridifyQuery();

        var query = _context.PaymentTransactions
            .AsNoTracking()
            .Where(t => t.Status == PaymentTransactionStatus.Unapplied)
            .ApplyFiltering(gridifyQuery);

        var count = await query.CountAsync(cancellationToken);

        // Default: dana yang paling baru diterima di atas
        query = string.IsNullOrWhiteSpace(gridifyQuery.OrderBy)
            ? query.OrderByDescending(t => t.SettledAt)
            : query.ApplyOrdering(gridifyQuery);

        var transactions = await query
            .Skip((gridifyQuery.Page - 1) * gridifyQuery.PageSize)
            .Take(gridifyQuery.PageSize)
            .ToListAsync(cancellationToken);

        // Premium + cicilan + user untuk halaman ini saja, dalam satu query
        var premiumIds = transactions.Select(t => t.PremiumId).Distinct().ToList();
        var premiums = await _context.Premiums
            .AsNoTracking()
            .Include(p => p.Installments)
            .Include(p => p.User)
            .Where(p => premiumIds.Contains(p.Id))
            .ToListAsync(cancellationToken);
        var premiumById = premiums.ToDictionary(p => p.Id);

        var data = new List<UnappliedPaymentDto>();
        foreach (var transaction in transactions)
        {
            var dto = new UnappliedPaymentDto();
            transaction.CopyTo(dto);

            if (premiumById.TryGetValue(transaction.PremiumId, out var premium))
            {
                dto.UserName = premium.User.Name;
                dto.UserEmail = premium.User.Email;
                dto.PremiumStatus = premium.Status;
                dto.InstallmentNumber = premium.Installments
                    .FirstOrDefault(i => i.Id == transaction.InstallmentId)?.InstallmentNumber ?? 0;
                dto.CanAllocate = premium.Status == PremiumStatus.Active
                                  && premium.NextUnpaidInstallment()?.Amount == transaction.Amount;
            }

            data.Add(dto);
        }

        return Result<PaginatedResult<UnappliedPaymentDto>>.Success(new PaginatedResult<UnappliedPaymentDto>
        {
            Data = data,
            Count = count,
            Page = gridifyQuery.Page,
            PageSize = gridifyQuery.PageSize,
            TotalPages = (int)Math.Ceiling(count / (double)gridifyQuery.PageSize)
        });
    }
}
