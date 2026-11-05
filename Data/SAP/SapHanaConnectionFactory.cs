using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Sap.Data.Hana;
using System.Data;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    /// <summary>
    /// Factory for creating and managing SAP HANA connections for Dapper.
    /// Provides both low-level CreateConnection() and high-level WithConnectionAsync() patterns.
    /// </summary>
    public class SapHanaConnectionFactory
    {
        private readonly string _connectionString;
        private readonly ILogger<SapHanaConnectionFactory>? _logger;

        /// <summary>
        /// Initializes a new instance with optional logging.
        /// </summary>
        /// <param name="configuration">Application configuration</param>
        /// <param name="logger">Optional logger for diagnostics</param>
        public SapHanaConnectionFactory(
            IConfiguration configuration,
            ILogger<SapHanaConnectionFactory>? logger = null)
        {
            _logger = logger;

            var baseConnectionString = configuration.GetConnectionString("SapHanaConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'SapHanaConnection' not found in configuration. " +
                    "Please add it to appsettings.json under 'ConnectionStrings'.");

            // Build connection string with pooling parameters
            var builder = new HanaConnectionStringBuilder(baseConnectionString)
            {
                Pooling = true,
                MaxPoolSize = 100,
                MinPoolSize = 10,
                ConnectionLifetime = 300,
                ConnectionTimeout = 30
            };
            _connectionString = builder.ToString();

            _logger?.LogInformation("SapHanaConnectionFactory initialized with connection pooling enabled");
        }

        // =====================================================================
        // 🔹 LOW-LEVEL: Create raw connection (caller manages lifecycle)
        // =====================================================================

        /// <summary>
        /// Creates a new HanaConnection instance.
        /// Caller is responsible for opening, using, and disposing the connection.
        /// </summary>
        public HanaConnection CreateConnection()
        {
            return new HanaConnection(_connectionString);
        }

        // =====================================================================
        // 🔹 HIGH-LEVEL: Managed async connection patterns (auto-dispose)
        // =====================================================================

        /// <summary>
        /// Executes an async action with a managed HanaConnection that returns a value.
        /// Automatically opens the connection, executes the action, and disposes the connection.
        /// Ideal for Dapper QueryAsync, QueryFirstOrDefaultAsync, etc.
        /// </summary>
        /// <typeparam name="T">The return type of the action</typeparam>
        /// <param name="action">Async function that receives an open HanaConnection</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>The result of the action</returns>
        public async Task<T> WithConnectionAsync<T>(
            Func<HanaConnection, Task<T>> action,
            CancellationToken cancellationToken = default)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);

            try
            {
                _logger?.LogDebug("Executing async query with HANA connection");
                return await action(connection);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error executing HANA query: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Executes an async action with a managed HanaConnection (void return).
        /// Automatically opens the connection, executes the action, and disposes the connection.
        /// Ideal for Dapper ExecuteAsync, ExecuteScalarAsync, etc.
        /// </summary>
        /// <param name="action">Async action that receives an open HanaConnection</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        public async Task WithConnectionAsync(
            Func<HanaConnection, Task> action,
            CancellationToken cancellationToken = default)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);

            try
            {
                _logger?.LogDebug("Executing async command with HANA connection");
                await action(connection);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error executing HANA command: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Executes a synchronous action with a managed HanaConnection.
        /// Use sparingly - prefer async methods for web applications.
        /// </summary>
        /// <typeparam name="T">The return type of the action</typeparam>
        /// <param name="action">Function that receives an open HanaConnection</param>
        /// <returns>The result of the action</returns>
        public T WithConnection<T>(Func<HanaConnection, T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            using var connection = CreateConnection();
            connection.Open();

            try
            {
                _logger?.LogDebug("Executing sync query with HANA connection");
                return action(connection);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error executing sync HANA query: {Message}", ex.Message);
                throw;
            }
        }

        
        public void WithConnection(Action<HanaConnection> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            using var connection = CreateConnection();
            connection.Open();

            try
            {
                _logger?.LogDebug("Executing sync command with HANA connection");
                action(connection);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error executing sync HANA command: {Message}", ex.Message);
                throw;
            }
        }

        
        public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await WithConnectionAsync(async conn =>
                {
                    // Execute a lightweight query to verify database access
                    var result = await conn.ExecuteScalarAsync<int>(
                        "SELECT 1 FROM DUMMY",
                        commandTimeout: 5);
                    return result == 1;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "HANA connection test failed: {Message}", ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Gets the configured connection string (for diagnostics only - do not log in production).
        /// </summary>
        internal string GetConnectionStringForDiagnostics() => _connectionString;
    }
}