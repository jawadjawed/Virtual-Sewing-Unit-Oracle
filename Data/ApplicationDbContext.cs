using System.Data;
using System.Data.Common;
using Dapper;
using Oracle.ManagedDataAccess.Client;

namespace Virtual_Sweing_Unit_Web_Based.Data
{
    
    public sealed class ApplicationDbContext : IApplicationDbContext
    {
        private readonly string _connectionString;
        private readonly int _commandTimeout;
        private readonly ILogger<ApplicationDbContext> _logger;

        private DbConnection? _connection;
        private DbTransaction? _transaction;

        public ApplicationDbContext(IConfiguration configuration, ILogger<ApplicationDbContext> logger)
        {
            _connectionString = configuration.GetConnectionString("OracleDb")
                ?? throw new InvalidOperationException("Connection string 'OracleDb' is missing.");
            _commandTimeout = configuration.GetValue("Database:CommandTimeoutSeconds", 30);
            _logger = logger;
        }

        public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken ct = default) =>
            RunAsync<IReadOnlyList<T>>(async c => (await c.QueryAsync<T>(Command(sql, param, ct))).AsList(), ct);

        public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken ct = default) =>
            RunAsync<T?>(async c => await c.QueryFirstOrDefaultAsync<T>(Command(sql, param, ct)), ct);

        public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CancellationToken ct = default) =>
            RunAsync<T?>(async c => await c.ExecuteScalarAsync<T>(Command(sql, param, ct)), ct);

        public Task<int> ExecuteAsync(string sql, object? param = null, CancellationToken ct = default) =>
            RunAsync(c => c.ExecuteAsync(Command(sql, param, ct)), ct);

        public async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default)
        {
            // A nested call joins the outer transaction
            if (_transaction is not null) return await work();

            await using var connection = new OracleConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

            _connection = connection;
            _transaction = transaction;
            try
            {
                var result = await work();
                await transaction.CommitAsync(ct);
                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); }
                catch (Exception rollbackEx) { _logger.LogError(rollbackEx, "Transaction rollback failed"); }
                throw;
            }
            finally
            {
                _connection = null;
                _transaction = null;
            }
        }

        private async Task<T> RunAsync<T>(Func<DbConnection, Task<T>> action, CancellationToken ct)
        {
            if (_connection is not null) return await action(_connection);

            await using var connection = new OracleConnection(_connectionString);
            await connection.OpenAsync(ct);
            return await action(connection);
        }

        
        private CommandDefinition Command(string sql, object? param, CancellationToken ct) =>
            new(sql, param, _transaction, _commandTimeout, cancellationToken: ct);
    }
}