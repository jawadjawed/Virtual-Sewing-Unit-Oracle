namespace Virtual_Sweing_Unit_Web_Based.Data
{
    public interface IApplicationDbContext
    {
        Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken ct = default);
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken ct = default);
        Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CancellationToken ct = default);
        Task<int> ExecuteAsync(string sql, object? param = null, CancellationToken ct = default);

        /// <summary>All context calls made inside 'work' share one connection and transaction.</summary>
        Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default);
    }
}