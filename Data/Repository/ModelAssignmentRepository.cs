using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using System.Data;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class ModelAssignmentRepository : INewModelAssignmentRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<ModelAssignmentRepository> _logger;
        public ModelAssignmentRepository(SapHanaConnectionFactory connectionFactory, ILogger<ModelAssignmentRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // Defensive: trims/upper-cases is_active, treats blank/zero/null end_date as "no end date",
        // and casts line_id consistently on both sides of the join.
        private const string GetActiveLinesQuery = @"
        SELECT
            CAST(a.model_master_id AS INTEGER) AS ModelMasterId,
            CAST(a.line_id AS INTEGER)         AS LineId,
            l.line_name                        AS LineName
        FROM zpp_vs_model_asg a
        LEFT JOIN zpp_vs_line l ON CAST(a.line_id AS INTEGER) = CAST(l.line_id AS INTEGER)
        WHERE UPPER(TRIM(a.is_active)) IN ('1', 'Y', 'YES', 'TRUE')
          AND CAST(a.model_master_id AS INTEGER) IN :modelMasterIds
          AND (
                a.end_date IS NULL
                OR TRIM(a.end_date) = ''
                OR CAST(a.end_date AS DECIMAL) = 0
                OR CAST(a.end_date AS DECIMAL) >= CAST(TO_VARCHAR(CURRENT_DATE, 'YYYYMMDD') AS DECIMAL)
              )
        ORDER BY a.start_date DESC";

        // Unfiltered diagnostic query - use this to prove whether rows exist at all
        // before the WHERE filters chop them out.
        private const string DiagnosticRawQuery = @"
SELECT
    a.model_master_id AS RawModelMasterId,
    a.line_id         AS RawLineId,
    a.is_active       AS RawIsActive,
    a.end_date        AS RawEndDate
FROM zpp_vs_model_asg a
WHERE CAST(a.model_master_id AS INTEGER) IN :modelMasterIds";

        private class ActiveLineRow
        {
            public int ModelMasterId { get; set; }
            public int LineId { get; set; }
            public string? LineName { get; set; }
        }

        private class RawAssignmentRow
        {
            public int? RawModelMasterId { get; set; }
            public int? RawLineId { get; set; }
            public string? RawIsActive { get; set; }
            public string? RawEndDate { get; set; }
        }

        public async Task<ILookup<int, string>> GetActiveLineNamesByModelMasterIdsAsync(IEnumerable<int> modelMasterIds)
        {
            var ids = modelMasterIds?.Distinct().ToList() ?? new List<int>();
            if (ids.Count == 0)
                return Enumerable.Empty<(int, string)>().ToLookup(x => x.Item1, x => x.Item2);

            var parameters = new DynamicParameters();
            parameters.Add("modelMasterIds", ids);

            try
            {
                return await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    var rows = (await conn.QueryAsync<ActiveLineRow>(GetActiveLinesQuery, parameters)).ToList();

                    _logger.LogInformation(
                        "Line assignment lookup: {RequestedCount} model IDs requested, {RowCount} active line rows returned",
                        ids.Count, rows.Count);

                    if (rows.Count == 0)
                    {
                        var raw = (await conn.QueryAsync<RawAssignmentRow>(DiagnosticRawQuery, parameters)).ToList();

                        foreach (var r in raw)
                        {
                            _logger.LogWarning(
                                "Raw assignment row (unfiltered): ModelMasterId={ModelMasterId}, LineId={LineId}, IsActive='{IsActive}', EndDate='{EndDate}'",
                                r.RawModelMasterId, r.RawLineId, r.RawIsActive, r.RawEndDate);
                        }
                        if (raw.Count == 0)
                        {
                            _logger.LogWarning("No zpp_vs_model_asg rows exist at all for the requested model IDs: [{Ids}]",
                                string.Join(",", ids));
                        }
                    }

                    return rows
                        .Where(r => !string.IsNullOrWhiteSpace(r.LineName))
                        .ToLookup(r => r.ModelMasterId, r => r.LineName!);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active line assignments for {Count} models", ids.Count);
                throw new InvalidOperationException($"Failed to retrieve line assignments: {ex.Message}", ex);
            }
        }
    }
}