using Microsoft.EntityFrameworkCore;
using TradeExecutor.api.Models;

namespace TradeExecutor.api.Data
{
    public interface ITradeRepository
    {
        Task Add(Trade trade);
        Task Update(Trade trade);
        Task<Trade?> GetById(string id);
        Task<Dictionary<string, Trade>> GetAll();
    }

    public class TradeRespository(
        TradeDbContext tradeDbContext,
        ILogger<TradeRespository> logger
        ) : ITradeRepository
    {
        public async Task Add(Trade trade)
        {
            await tradeDbContext.Trades.AddAsync(trade);
            await Save(trade.Id);
        }

        public async Task Update(Trade trade)
        {
            tradeDbContext.Trades.Update(trade);
            await Save(trade.Id);
        }

        public async Task<Trade?> GetById(string id)
        {
            return await tradeDbContext.Trades.FindAsync(id);
        }

        public async Task<Dictionary<string, Trade>> GetAll()
        {
            return await tradeDbContext.Trades.ToDictionaryAsync(x => x.Id);
        }

        private async Task Save(string id)
        {
            try
            {
                await tradeDbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while saving trade with Id: '{tradeId}' to the database.", id);
                throw;
            }

        }
    }
}
