using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TradeExecutor.api.Data;
using TradeExecutor.api.Models;

namespace TradeExecutor.tests
{
    public class TradeRepositoryTests
    {
        private readonly TradeDbContext _dbContext;
        private readonly ITradeRepository _tradeRepository;

        public TradeRepositoryTests()
        {
            var options = new DbContextOptionsBuilder<TradeDbContext>()
                .UseInMemoryDatabase("TradesDb_RepoTest")
                .Options;

            _dbContext = new TradeDbContext(options);
            var mockLogger = new Mock<ILogger<TradeRespository>>();
            _tradeRepository = new TradeRespository(_dbContext, mockLogger.Object);
        }

        [Fact]
        public async Task Add_ShouldPersistTrade()
        {
            var trade = new Trade
            {
                Id = "T100",
                Instrument = "EURUSD",
                TradeType = TradeType.Buy,
                Quantity = 100,
                Price = 1.2345m,
                Currency = "EUR",
                Counterparty = "BankX",
                CustomerId = "cust_01"
            };

            await _tradeRepository.Add(trade);

            var persisted = await _dbContext.Trades.FindAsync("T100");
            Assert.NotNull(persisted);
            Assert.Equal("EURUSD", persisted.Instrument);
        }

       [Fact]
    public async Task Update_ShouldModifyTrade()
        {
            var trade = new Trade
            {
                Id = "T101",
                Instrument = "GBPUSD",
                TradeType = TradeType.Sell,
                Quantity = 50,
                Price = 1.4567m,
                Currency = "GBP",
                Counterparty = "BankY",
                CustomerId = "cust_02"
            };

            _dbContext.Trades.Add(trade);
            await _dbContext.SaveChangesAsync();

            trade.Quantity = 75;
            trade.Price = 1.5000m;

            await _tradeRepository.Update(trade);

            var updated = await _dbContext.Trades.FindAsync("T101");
            Assert.Equal(75, updated?.Quantity);
            Assert.Equal(1.5000m, updated?.Price);
        }

        [Fact]
        public async Task GetAll_ShouldReturnDictionaryOfTrades()
        {
            var trades = new List<Trade>
        {
            new() { Id = "T102", Instrument = "USDJPY", TradeType = TradeType.Buy, Quantity = 10, Price = 110.25m, Currency = "USD", Counterparty = "BankZ", CustomerId = "cust_03" },
            new() { Id = "T103", Instrument = "AUDUSD", TradeType = TradeType.Sell, Quantity = 20, Price = 0.75m, Currency = "AUD", Counterparty = "BankW", CustomerId = "cust_04" }
        };

            _dbContext.Trades.AddRange(trades);
            await _dbContext.SaveChangesAsync();

            var result = await _tradeRepository.GetAll();

            Assert.Equal(2, result.Count);
            Assert.True(result.ContainsKey("T102"));
            Assert.True(result.ContainsKey("T103"));
        }
    }
}
