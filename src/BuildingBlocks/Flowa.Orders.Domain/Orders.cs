namespace Flowa.Orders.Domain;

public enum OrderSide { Buy = 1, Sell = 2 }
public enum OrderStatus { Accepted = 1, Rejected = 2 }

public sealed record OrderRequest(string ClientOrderId, string Symbol, OrderSide Side, int Quantity, decimal Price)
{
    private static readonly HashSet<string> Symbols = ["PETR4", "VALE3", "VIIA4"];

    public static OrderRequest Create(string clientOrderId, string symbol, OrderSide side, int quantity, decimal price)
    {
        if (string.IsNullOrWhiteSpace(clientOrderId)) throw new DomainException("O identificador da ordem é obrigatório.");
        if (!Symbols.Contains(symbol)) throw new DomainException("Símbolo inválido.");
        if (!Enum.IsDefined(side)) throw new DomainException("Lado inválido.");
        if (quantity is <= 0 or >= 100_000) throw new DomainException("A quantidade deve ser maior que zero e menor que 100.000.");
        if (price <= 0 || price >= 1_000 || decimal.Round(price, 2) != price)
            throw new DomainException("O preço deve ser positivo, menor que 1.000 e múltiplo de 0,01.");
        return new(clientOrderId, symbol, side, quantity, price);
    }
}

public sealed record ProcessedOrder(Guid Id, string ClientOrderId, string Symbol, OrderSide Side,
    int Quantity, decimal Price, OrderStatus Status, string? RejectionReason, DateTimeOffset CreatedAt);

public static class ExposurePolicy
{
    public const decimal Limit = 100_000_000m;

    public static decimal CalculateNext(decimal current, OrderRequest order) =>
        current + (order.Side == OrderSide.Buy ? order.Price * order.Quantity : -order.Price * order.Quantity);

    public static bool IsWithinLimit(decimal exposure) => Math.Abs(exposure) <= Limit;
}

public sealed class DomainException(string message) : Exception(message);
