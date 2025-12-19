using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using TradeExecutor.api.Data;
using TradeExecutor.api.Messaging;
using TradeExecutor.api.Models;

namespace TradeExecutor.api.Services;

public interface ITradeCache
{
    ConcurrentDictionary<string, Trade> Trades { get; }
}

public class TradeCache : ITradeCache
{
    public ConcurrentDictionary<string, Trade> Trades { get; } = new();
}

public interface ITradeService
{
    Task<Trade> Add(TradeRequestModel tradeInput);
    Task<Trade> Update(TradeRequestModel request);
    Task<Trade?> Get(string tradeId);
    Task<List<Trade>> GetAll();
}

public class TradeService(
    ITradeRepository tradeRepository,
    IMessagingService messagingService,
    ITradeCache tradeCache,
    ILogger<TradeService> logger
) : ITradeService
{
    private readonly ConcurrentDictionary<string, Trade> _tradesCache = tradeCache.Trades;

    public async Task<Trade> Add(TradeRequestModel request)
    {
        var trade = new Trade
        {
            Id = Guid.NewGuid().ToString(),
            ExecutionTimestamp = DateTime.UtcNow,
            Status = TradeStatus.Initiated
        };
        trade.Map(request);
        await tradeRepository.Add(trade);

        logger.LogInformation("Created trade with Id: {tradeId}", trade.Id);
        messagingService.PublishAsync(trade);
        _tradesCache[trade.Id] = trade;
        return trade;
    }

    public async Task<Trade> Update(TradeRequestModel request)
    {
        if (string.IsNullOrEmpty(request.Id))
            throw new ArgumentException("Unable to update trade. Trade Id is missing");

        var trade = await Get(request.Id);
        if (trade == null)
            throw new ArgumentException($"Unable to update trade. Trade with Id: '{request.Id}', does not exist");

        trade.Map(request);
        await tradeRepository.Update(trade);
        logger.LogInformation("Updated trade with Id: {tradeId}", trade.Id);

        messagingService.PublishAsync(trade);
        _tradesCache[trade.Id] = trade;
        return trade;
    }

    public async Task<Trade?> Get(string tradeId)
    {
        if (_tradesCache.IsNullOrEmpty()) await GetAll();

        _tradesCache.TryGetValue(tradeId, out var trade);
        return trade;
    }

    public async Task<List<Trade>> GetAll()
    {
        if (_tradesCache.IsNullOrEmpty())
        {
            if (_tradesCache.IsEmpty)
            {
                var tradesDict = await tradeRepository.GetAll();
                foreach (var trade in tradesDict)
                {
                    _tradesCache.TryAdd(trade.Key, trade.Value);
                }
            }
        }

        return _tradesCache.Values.ToList();
    }
}