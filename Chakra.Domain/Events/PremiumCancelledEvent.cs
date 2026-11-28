using Chakra.Domain.Entities.Common;

namespace Chakra.Domain.Events;

public sealed record PremiumCancelledEvent(PremiumId PremiumId) : IDomainEvent;
