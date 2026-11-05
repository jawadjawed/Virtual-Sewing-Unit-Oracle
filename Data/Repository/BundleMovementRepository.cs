using FastReport;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Sap.Data.Hana;
using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement;
namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class BundleMovementRepository : IBundleMovementRepository
    {
        private const string TblMovement = "zpp_vs_bndmvmt";
        private const string TblProcess = "zpp_vs_process";
        private const string TblBundles = "zpp_cjcbundles";


        private const string DateTimeDigitsFormat = "yyyyMMddHHmmss";
        private const string DateTimeDigitsSqlMask = "YYYYMMDDHH24MISS";
        private const int OpenCputmSentinel = 0;

        private readonly SapHanaConnectionFactory _factory;
        private readonly ILogger<BundleMovementRepository>? _logger;

        public BundleMovementRepository(
            SapHanaConnectionFactory factory,
            ILogger<BundleMovementRepository>? logger = null)
        {
            _factory = factory;
            _logger = logger;
        }

        public async Task<IEnumerable<ProcessDTO>> GetAllProcessesAsync(CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                const string sql = $@"
                    SELECT
                        process_id  AS {nameof(ProcessDTO.ProcessId)},
                        process_name AS {nameof(ProcessDTO.ProcessName)}
                    FROM {TblProcess}
                    ORDER BY process_name";

                var cmd = new CommandDefinition(sql, cancellationToken: ct);
                return await conn.QueryAsync<ProcessDTO>(cmd);
            }, ct);
        }

        public async Task<ProcessDTO?> GetProcessByIdAsync(string processId, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                const string sql = $@"
                    SELECT
                        process_id  AS {nameof(ProcessDTO.ProcessId)},
                        PROCESS_NAME AS {nameof(ProcessDTO.ProcessName)}
                    FROM {TblProcess}
                    WHERE process_id = :ProcessId";

                var cmd = new CommandDefinition(sql, new { ProcessId = processId }, cancellationToken: ct);
                return await conn.QueryFirstOrDefaultAsync<ProcessDTO>(cmd);
            }, ct);
        }

        public async Task<IEnumerable<BundleMovementDTO>> GetMovementsByProcessAsync(
            string processId, int top = 200, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = $@"
                    SELECT TOP {top}
                        m.bm_id       AS {nameof(BundleMovementDTO.BmId)},
                        m.bndid       AS {nameof(BundleMovementDTO.Bndid)},
                        m.tpcs        AS {nameof(BundleMovementDTO.Tpcs)},
                        m.actualpcs   AS {nameof(BundleMovementDTO.ActualPcs)},
                        m.remarks     AS {nameof(BundleMovementDTO.Remarks)},
                        m.process_id  AS {nameof(BundleMovementDTO.ProcessId)},
                        p.PROCESS_NAME AS {nameof(BundleMovementDTO.ProcessName)},
                        TO_TIMESTAMP(TO_VARCHAR(m.cpudt), '{DateTimeDigitsSqlMask}') AS {nameof(BundleMovementDTO.Cpudt)},
                        CASE WHEN m.cputm = 0 THEN NULL
                             ELSE TO_TIMESTAMP(TO_VARCHAR(m.cputm), '{DateTimeDigitsSqlMask}')
                        END AS {nameof(BundleMovementDTO.Cputm)},
                        m.username    AS {nameof(BundleMovementDTO.Username)}
                    FROM {TblMovement} m
                    LEFT JOIN {TblProcess} p ON p.process_id = m.process_id
                    WHERE m.process_id = :ProcessId
                    ORDER BY m.cpudt DESC";

                var cmd = new CommandDefinition(sql, new { ProcessId = processId }, cancellationToken: ct);
                return await conn.QueryAsync<BundleMovementDTO>(cmd);
            }, ct);
        }

        public async Task<BundleMovementDTO?> GetOpenScanAsync(
            string bndid, string processId, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                const string sql = $@"
                    SELECT TOP 1
                        m.bm_id       AS {nameof(BundleMovementDTO.BmId)},
                        m.bndid       AS {nameof(BundleMovementDTO.Bndid)},
                        m.tpcs        AS {nameof(BundleMovementDTO.Tpcs)},
                        m.actualpcs   AS {nameof(BundleMovementDTO.ActualPcs)},
                        m.remarks     AS {nameof(BundleMovementDTO.Remarks)},
                        m.process_id  AS {nameof(BundleMovementDTO.ProcessId)},
                        p.PROCESS_NAME AS {nameof(BundleMovementDTO.ProcessName)},
                        TO_TIMESTAMP(TO_VARCHAR(m.cpudt), '{DateTimeDigitsSqlMask}') AS {nameof(BundleMovementDTO.Cpudt)},
                        CASE WHEN m.cputm = 0 THEN NULL
                             ELSE TO_TIMESTAMP(TO_VARCHAR(m.cputm), '{DateTimeDigitsSqlMask}')
                        END AS {nameof(BundleMovementDTO.Cputm)},
                        m.username    AS {nameof(BundleMovementDTO.Username)}
                    FROM {TblMovement} m
                    LEFT JOIN {TblProcess} p ON p.process_id = m.process_id
                    WHERE m.bndid = :Bndid
                      AND m.process_id = :ProcessId
                      AND m.cputm = :OpenSentinel
                    ORDER BY m.cpudt DESC";

                var cmd = new CommandDefinition(
                    sql,
                    new { Bndid = bndid, ProcessId = processId, OpenSentinel = OpenCputmSentinel },
                    cancellationToken: ct);
                return await conn.QueryFirstOrDefaultAsync<BundleMovementDTO>(cmd);
            }, ct);
        }

        public async Task<string> ScanInAsync(ScanInRequestDTO request, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {

                const string nextIdSql = $@"
                    SELECT LPAD(IFNULL(MAX(CAST(bm_id AS INTEGER)), 0) + 1, 10, '0')
                    FROM {TblMovement}";

                var bmId = await conn.ExecuteScalarAsync<string>(
                    new CommandDefinition(nextIdSql, cancellationToken: ct));


                var cpudt = DateTime.Now.ToString(DateTimeDigitsFormat);

                const string insertSql = $@"
                    INSERT INTO {TblMovement}
                        (bm_id, bndid, tpcs, actualpcs, remarks, process_id, cpudt, cputm, username)
                    VALUES
                        (:BmId, :Bndid, :Tpcs, :ActualPcs, :Remarks, :ProcessId, :Cpudt, :Cputm, :Username)";

                await conn.ExecuteAsync(new CommandDefinition(insertSql, new
                {
                    BmId = bmId,
                    request.Bndid,
                    request.Tpcs,
                    ActualPcs = request.Tpcs,
                    Remarks = string.Empty,
                    request.ProcessId,
                    Cpudt = cpudt,
                    Cputm = OpenCputmSentinel,
                    Username = string.Empty
                }, cancellationToken: ct));

                _logger?.LogInformation(
                    "Scan-in: bundle {Bndid} -> process {ProcessId} (bm_id {BmId})",
                    request.Bndid, request.ProcessId, bmId);

                return bmId;
            }, ct);
        }

        public async Task<bool> ScanOutAsync(ScanOutRequestDto request, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {

                var cputm = DateTime.Now.ToString(DateTimeDigitsFormat);

                const string sql = $@"
                    UPDATE {TblMovement}
                    SET actualpcs = :ActualPcs,
                        remarks   = :Remarks,
                        cputm     = :Cputm,
                        username  = :Username
                    WHERE bm_id = :BmId
                      AND cputm = :OpenSentinel";

                var rows = await conn.ExecuteAsync(new CommandDefinition(sql, new
                {
                    request.BmId,
                    request.ActualPcs,
                    request.Remarks,
                    Cputm = cputm,
                    request.Username,
                    OpenSentinel = OpenCputmSentinel
                }, cancellationToken: ct));

                _logger?.LogInformation(
                    "Scan-out: bm_id {BmId} actualpcs {ActualPcs} ({Rows} row(s) affected)",
                    request.BmId, request.ActualPcs, rows);

                return rows == 1;
            }, ct);
        }


        public async Task<BundleMovementDTO?> GetOpenScanForBundleAsync(
            string bndid, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                const string sql = $@"
                    SELECT TOP 1
                        m.bm_id       AS {nameof(BundleMovementDTO.BmId)},
                        m.bndid       AS {nameof(BundleMovementDTO.Bndid)},
                        m.tpcs        AS {nameof(BundleMovementDTO.Tpcs)},
                        m.actualpcs   AS {nameof(BundleMovementDTO.ActualPcs)},
                        m.remarks     AS {nameof(BundleMovementDTO.Remarks)},
                        m.process_id  AS {nameof(BundleMovementDTO.ProcessId)},
                        p.PROCESS_NAME AS {nameof(BundleMovementDTO.ProcessName)},
                        TO_TIMESTAMP(TO_VARCHAR(m.cpudt), '{DateTimeDigitsSqlMask}') AS {nameof(BundleMovementDTO.Cpudt)},
                        CASE WHEN m.cputm = 0 THEN NULL
                             ELSE TO_TIMESTAMP(TO_VARCHAR(m.cputm), '{DateTimeDigitsSqlMask}')
                        END AS {nameof(BundleMovementDTO.Cputm)},
                        m.username    AS {nameof(BundleMovementDTO.Username)}
                    FROM {TblMovement} m
                    LEFT JOIN {TblProcess} p ON p.process_id = m.process_id
                    WHERE m.bndid = :Bndid
                      AND m.cputm = :OpenSentinel
                    ORDER BY m.cpudt DESC";

                var cmd = new CommandDefinition(
                    sql, new { Bndid = bndid, OpenSentinel = OpenCputmSentinel }, cancellationToken: ct);
                return await conn.QueryFirstOrDefaultAsync<BundleMovementDTO>(cmd);
            }, ct);
        }

        public async Task<BundleDetailsDTO?> GetBundleDetailsAsync(string bndid, CancellationToken ct = default)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                const string sql = $@"
            SELECT
                bnd.bndid   AS {nameof(BundleFlatRow.Bndid)},
                bnd.cjcno   AS {nameof(BundleFlatRow.Cjcno)},
                bnd.bndno   AS {nameof(BundleFlatRow.Bndno)},
                bnd.rngid   AS {nameof(BundleFlatRow.Rngid)},
                bnd.rollno  AS {nameof(BundleFlatRow.Rollno)},
                bnd.sosize  AS {nameof(BundleFlatRow.Sosize)},
                bnd.tpcs    AS {nameof(BundleFlatRow.Tpcs)},
                bnd.rejpcs  AS {nameof(BundleFlatRow.RejPcs)},
                bnd.balpcs  AS {nameof(BundleFlatRow.BalPcs)},
                bnd.usnam   AS {nameof(BundleFlatRow.Usnam)},
                TO_DATE(bnd.cpudt, 'YYYYMMDD') AS {nameof(BundleFlatRow.Cpudt)},
                TO_TIME(bnd.cputm, 'HH24MISS') AS {nameof(BundleFlatRow.Cputm)},

                TRIM(sod.bstkd)       AS {nameof(BundleFlatRow.Style)},
                TRIM(sod.vbeln)       AS {nameof(BundleFlatRow.SoNumber)},
                TRIM(sod.ihrez_e)     AS {nameof(BundleFlatRow.Workorder)},
                TRIM(socol.colortext) AS {nameof(BundleFlatRow.ComboColor)},
                TRIM(pcol.colortext)  AS {nameof(BundleFlatRow.FabricColor)}
            FROM {TblBundles} bnd
            LEFT JOIN zpp_cjcdetails jc
                   ON TRIM(jc.cyy) || '-' || TRIM(jc.cmm) || '-' || TRIM(jc.jobcard) = bnd.cjcno
                  AND TRIM(jc.cancel) = ''
                  AND TRIM(jc.status) IN ('O', 'C')
            LEFT JOIN vbkd sod
                   ON sod.vbeln = jc.vbeln AND sod.posnr = '000000'
            LEFT JOIN zpp_colorlist socol
                   ON TRIM(socol.colorid) = TRIM(jc.socolid)
            LEFT JOIN zpp_colorlist pcol
                   ON TRIM(pcol.colorid) = TRIM(jc.pcolid)
            WHERE bnd.bndid = :Bndid
            LIMIT 1";

                var cmd = new CommandDefinition(sql, new { Bndid = bndid }, cancellationToken: ct);
                var row = await conn.QueryFirstOrDefaultAsync<BundleFlatRow>(cmd);
                return row?.ToDto();
            }, ct);
        }

        private class BundleFlatRow
        {
            public string Bndid { get; set; } = string.Empty;
            public string Cjcno { get; set; } = string.Empty;
            public string Bndno { get; set; } = string.Empty;
            public string Rngid { get; set; } = string.Empty;
            public int Rollno { get; set; }
            public string Sosize { get; set; } = string.Empty;
            public int Tpcs { get; set; }
            public int RejPcs { get; set; }
            public int BalPcs { get; set; }
            public string Usnam { get; set; } = string.Empty;
            public DateTime? Cpudt { get; set; }
            public TimeSpan? Cputm { get; set; }   // was DateTime? — fixes the TimeSpan cast error

            public string? Style { get; set; }
            public string? SoNumber { get; set; }
            public string? Workorder { get; set; }
            public string? ComboColor { get; set; }
            public string? FabricColor { get; set; }

            public BundleDetailsDTO ToDto() => new()
            {
                Bndid = Bndid,
                Cjcno = Cjcno,
                Bndno = Bndno,
                Rngid = Rngid,
                Rollno = Rollno,
                Sosize = Sosize,
                Tpcs = Tpcs,
                RejPcs = RejPcs,
                BalPcs = BalPcs,
                Usnam = Usnam,
                Cpudt = Cpudt,
                Cputm = Cputm,
                JobCard = (Style, SoNumber, Workorder, ComboColor, FabricColor) is (null, null, null, null, null)
                    ? null
                    : new BundleJobCardInfoDTO
                    {
                        Style = Style,
                        SoNumber = SoNumber,
                        Workorder = Workorder,
                        ComboColor = ComboColor,
                        FabricColor = FabricColor
                    }
            };
        }
    }
}
