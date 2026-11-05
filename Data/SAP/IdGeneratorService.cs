

using System.Collections.Concurrent;
using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IIdGeneratorService
    {
        Task<string> GetNextIdAsync(string tableName, string idColumn, SapHanaConnectionFactory factory);
    }

    public class InMemoryIdGeneratorService : IIdGeneratorService
    {
        
        private const int BlockSize = 50;

        private class IdBlock
        {
            
            public long NextValue;
           
            public long MaxValue;
        }

        private readonly ConcurrentDictionary<string, IdBlock> _blocks = new();
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
        private readonly ILogger<InMemoryIdGeneratorService> _logger;

        public InMemoryIdGeneratorService(ILogger<InMemoryIdGeneratorService> logger)
        {
            _logger = logger;
        }

        public async Task<string> GetNextIdAsync(string tableName, string idColumn, SapHanaConnectionFactory factory)
        {
            var block = _blocks.GetOrAdd(tableName, _ => new IdBlock { NextValue = 0, MaxValue = 0 });
            var gate = _locks.GetOrAdd(tableName, _ => new SemaphoreSlim(1, 1));

            while (true)
            {
                
                long candidate = Interlocked.Increment(ref block.NextValue);
                if (candidate < block.MaxValue)
                    return candidate.ToString();

                await gate.WaitAsync();
                try
                {
                  
                    if (candidate >= block.MaxValue)
                    {
                        var sql = $"SELECT COALESCE(MAX(TO_INT({idColumn})), 0) FROM {tableName}";
                        var currentMax = await factory.WithConnectionAsync(conn =>
                            conn.ExecuteScalarAsync<long>(sql));

                        var newBase = Math.Max(currentMax, block.NextValue == 0 ? 0 : block.NextValue - 1);

                        block.NextValue = newBase;              
                        block.MaxValue = newBase + BlockSize + 1;

                        _logger.LogInformation(
                            "Refilled ID block for {Table}: {From}-{To}",
                            tableName, newBase + 1, block.MaxValue - 1);
                    }
                }
                finally
                {
                    gate.Release();
                }
               
            }
        }
    }
}
