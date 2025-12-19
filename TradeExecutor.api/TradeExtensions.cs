using TradeExecutor.api.Models;

namespace TradeExecutor.api
{
    public static class TradeExtensions
    {
        public static void Map(this Trade trade, TradeRequestModel request)
        {
            trade.Instrument = request.Instrument;
            trade.TradeType = Enum.Parse<TradeType>(request.TradeType, true);
            trade.Quantity = request.Quantity;
            trade.Price = request.Price;
            trade.Currency = request.Currency;
            trade.Counterparty = request.Counterparty;
            trade.Fees = request.Fees ?? 0m;
            trade.SettlementTimestamp = request.SettlementTimestamp ?? null;
            trade.CustomerId = request.CustomerId;
        }
    }
}
