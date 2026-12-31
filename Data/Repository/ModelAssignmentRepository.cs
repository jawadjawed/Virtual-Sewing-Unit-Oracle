using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class ModelAssignmentRepository : INewModelAssignmentRepository
    {
        // Oracle allows at most 1000 items in an IN (...) list
        private const int OracleInListLimit = 1000;

        private readonly IApplicationDbContext _db;
        private readonly ILogger<ModelAssignmentRepository> _logger;

        public ModelAssignmentRepository(IApplicationDbContext db, ILogger<ModelAssignmentRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

       
        private const string GetActiveLinesQuery = @"
            SELECT
                a.MODLE_MASTER_ID AS ModelMasterId,
                a.FLOW            AS LineId,
                l.LINE_NAME       AS LineName
            FROM ZPP_VS_MODEL_ASG a
            LEFT JOIN ZPP_VS_LINE l ON l.LINE_ID = a.FLOW
            WHERE a.IS_ACTIVE = 1
              AND a.MODLE_MASTER_ID IN :modelMasterIds
              AND (a.END_DATE IS NULL OR a.END_DATE >= TRUNC(SYSDATE))
            ORDER BY a.START_DATE DESC";

        // Unfiltered diagnostic query: shows whether rows exist before the WHERE filters remove them
        private const string DiagnosticRawQuery = @"
            SELECT
                a.MODLE_MASTER_ID                           AS RawModelMasterId,
                a.FLOW                                      AS RawLineId,
                a.IS_ACTIVE                                 AS RawIsActive,
                TO_CHAR(a.END_DATE, 'YYYY-MM-DD HH24:MI:SS') AS RawEndDate
            FROM ZPP_VS_MODEL_ASG a
            WHERE a.MODLE_MASTER_ID IN :modelMasterIds";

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
            public int? RawIsActive { get; set; }
            public string? RawEndDate { get; set; }
        }

        public async Task<ILookup<int, string>> GetActiveLineNamesByModelMasterIdsAsync(IEnumerable<int> modelMasterIds)
        {
            var ids = modelMasterIds?.Distinct().ToList() ?? new List<int>();
            if (ids.Count == 0)
                return Enumerable.Empty<(int, string)>().ToLookup(x => x.Item1, x => x.Item2);

            try
            {
                var rows = new List<ActiveLineRow>();

                foreach (var chunk in ids.Chunk(OracleInListLimit))
                {
                    var result = await _db.QueryAsync<ActiveLineRow>(
                        GetActiveLinesQuery, new { modelMasterIds = chunk });
                    rows.AddRange(result);
                }

                _logger.LogInformation(
                    "Line assignment lookup: {RequestedCount} model IDs requested, {RowCount} active line rows returned",
                    ids.Count, rows.Count);

                if (rows.Count == 0)
                    await LogRawRowsAsync(ids);

                return rows
                    .Where(r => !string.IsNullOrWhiteSpace(r.LineName))
                    .ToLookup(r => r.ModelMasterId, r => r.LineName!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active line assignments for {Count} models", ids.Count);
                throw new InvalidOperationException($"Failed to retrieve line assignments: {ex.Message}", ex);
            }
        }

        private async Task LogRawRowsAsync(List<int> ids)
        {
            var rawCount = 0;

            foreach (var chunk in ids.Chunk(OracleInListLimit))
            {
                var raw = await _db.QueryAsync<RawAssignmentRow>(DiagnosticRawQuery, new { modelMasterIds = chunk });
                rawCount += raw.Count;

                foreach (var r in raw)
                {
                    _logger.LogWarning(
                        "Raw assignment row (unfiltered): ModelMasterId={ModelMasterId}, LineId={LineId}, IsActive={IsActive}, EndDate='{EndDate}'",
                        r.RawModelMasterId, r.RawLineId, r.RawIsActive, r.RawEndDate);
                }
            }

            if (rawCount == 0)
            {
                _logger.LogWarning("No ZPP_VS_MODEL_ASG rows exist at all for the requested model IDs: [{Ids}]",
                    string.Join(",", ids));
            }
        }
    }
}