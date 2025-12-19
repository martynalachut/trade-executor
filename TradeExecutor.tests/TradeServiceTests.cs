using Microsoft.Extensions.Logging;
using Moq;
using TradeExecutor.api.Data;
using TradeExecutor.api.Messaging;
using TradeExecutor.api.Models;
using TradeExecutor.api.Services;

namespace TradeExecutor.tests;

public class TradeServiceTests
{
    private readonly Mock<ITradeRepository> _mockTradeRepo = new();
    private readonly Mock<ITradeCache> _mockTradeCache = new();
    private readonly Mock<IMessagingService> _mockMessagingService = new();
    private readonly Mock<ILogger<TradeService>> _loggerMock = new();
    private readonly TradeService _tradeService;

    public TradeServiceTests()
    {
        _tradeService = new TradeService(
            _mockTradeRepo.Object, _mockMessagingService.Object, _mockTradeCache.Object,_loggerMock.Object);
    }


    [Fact]
    public async Task Add_ShouldAddTradeAndPublishMessage()
    {
        var tradeRequest = new TradeRequestModel
        {
            CustomerId = "user01",
            Instrument = "ABC",
            TradeType = "Buy",
            Quantity = 15,
            Price = 100m,
            Currency = "USD",
            Counterparty = "broker"
        };

        var trade = new Trade
        {
            Id = "1",
            CustomerId = "user01",
            Instrument = "ABC",
            TradeType = TradeType.Buy,
            Quantity = 15,
            Price = 100m,
            Currency = "USD",
            Counterparty = "broker"
        };

        var result = await _tradeService.Add(tradeRequest);

        Assert.NotNull(result);
        Assert.Equal("ABC", result.Instrument);
        _mockTradeRepo.Verify(r => r.Add(It.Is<Trade>(t => t.Id == result.Id)), Times.Once);
        _mockMessagingService.Verify(m => m.PublishAsync(It.IsAny<Trade>()), Times.Once);
    }

    [Fact]
    public async Task Update_ShouldUpdateTradeAndPublishMessage()
    {
        var existingTradeRequest = new TradeRequestModel
        {
            Id = "2",
            CustomerId = "user02",
            Instrument = "XYZ",
            TradeType = "Buy",
            Quantity = 5,
            Price = 55m,
            Currency = "EUR",
            Counterparty = "broker"
        };

        var tradeRequest = new TradeRequestModel
        {
            Id = "2",
            CustomerId = "user02",
            Instrument = "XYZ",
            TradeType = "Buy",
            Quantity = 10,
            Price = 55m,
            Currency = "EUR",
            Counterparty = "broker"
        };

        await _tradeService.Add(existingTradeRequest);
        var cachedTrade = await _tradeService.Get(existingTradeRequest.Id);

        var result = await _tradeService.Update(tradeRequest);

        Assert.NotNull(result);
        Assert.Equal("2", result.Id);
        Assert.Equal(TradeType.Buy, result.TradeType);
        Assert.Equal(10, result.Quantity);
        _mockTradeRepo.Verify(r => r.Update(It.Is<Trade>(t => t.Id == result.Id && t.Quantity == 20)), Times.Once);
        _mockMessagingService.Verify(m => m.PublishAsync(It.IsAny<Trade>()), Times.Once);
    }

    [Fact]
    public async Task Update_ShouldThrowIfTradeNotInCache()
    {
        var request = new TradeRequestModel { Id = "NonExistent", Instrument = "MSFT", Quantity = 10 };
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _tradeService.Update(request));
        Assert.Contains("does not exist", ex.Message);
    }


    [Fact]
    public async Task Get_ShouldReturnTrade()
    {
        var trade = new TradeRequestModel
        {
            Id = "3",
            CustomerId = "user03",
            Instrument = "DEF",
            TradeType = "Buy",
            Quantity = 20,
            Price = 200m,
            Currency = "GBP",
            Counterparty = "agent"
        };
        await _tradeService.Add(trade);

        var result = await _tradeService.Get(trade.Id);

        Assert.NotNull(result);
        Assert.Equal("3", result.Id);
        Assert.Equal("DEF", result.Instrument);
    }

    [Fact]
    public async Task GetAll_ShouldReturnAllTrades()
    {
        var trades = new Dictionary<string, Trade>
        {
            {"4", new()
            {
                Id = "4",
                Instrument = "AAA",
                TradeType = TradeType.Buy,
                Quantity = 1,
                Price = 10m,
                Currency = "USD",
                Counterparty = "cp1",
                CustomerId = "user_01"
            } },
            { "5", new()
            {
                Id = "5",
                Instrument = "BBB",
                TradeType = TradeType.Sell,
                Quantity = 2,
                Price = 20m,
                Currency = "EUR",
                Counterparty = "cp2",
                CustomerId = "user_02"
            } }
        };

        _mockTradeRepo.Setup(r => r.GetAll()).ReturnsAsync(trades);

        var result = await _tradeService.GetAll();

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Contains(result, t => t.Id == "4");
        Assert.Contains(result, t => t.Id == "5");
    }
}