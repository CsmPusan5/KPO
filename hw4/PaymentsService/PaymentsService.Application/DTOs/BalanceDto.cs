namespace PaymentsService.Application.DTOs;

public record BalanceDto(Guid AccountId, decimal Balance);
