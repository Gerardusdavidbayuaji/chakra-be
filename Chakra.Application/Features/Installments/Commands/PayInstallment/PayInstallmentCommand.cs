using Chakra.Application.Common;
using Chakra.Application.Features.Installments.Dtos;

namespace Chakra.Application.Features.Installments.Commands.PayInstallment;

public record PayInstallmentCommand(Guid InstallmentId) : IAdminRequest<Result<InstallmentResponseDto>>;
