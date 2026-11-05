using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.OpSetup;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    // ---------------------------------------------------------------------
    // Shared plumbing: uniform error shape ({ error, message }) that the existing JS already reads.
    // ---------------------------------------------------------------------
    public abstract class OpSetupApiBase : ControllerBase
    {
        protected string UserName
        {
            get
            {
                var n = User?.Identity?.Name ?? "SYSTEM";
                var i = n.LastIndexOf('\\');
                if (i >= 0) n = n[(i + 1)..];
                return n.Length > 10 ? n[..10] : n;      // USERNAME is CHAR10
            }
        }

        private static object Err(string m) => new { error = m, message = m };

        protected async Task<IActionResult> Run<T>(Func<Task<T>> action)
        {
            try { return Ok(await action()); }
            catch (KeyNotFoundException ex) { return NotFound(Err(ex.Message)); }
            catch (InvalidOperationException ex) { return Conflict(Err(ex.Message)); }
            catch (ArgumentException ex) { return BadRequest(Err(ex.Message)); }
        }

        protected Task<IActionResult> RunVoid(Func<Task> action) =>
            Run(async () => { await action(); return new { success = true }; });
    }

    // ---------------------------------------------------------------------
    // Operation master  (create an operation ONCE)
    // ---------------------------------------------------------------------
    [ApiController]
    [Route("api/op-master")]
    public class OpMasterApiController : OpSetupApiBase
    {
        private readonly IOpMasterService _svc;
        public OpMasterApiController(IOpMasterService svc) => _svc = svc;

        [HttpGet] public Task<IActionResult> GetPaged([FromQuery] OpMasterFilterDto filter) => Run(() => _svc.GetPagedAsync(filter));
        [HttpGet("{id:int}")] public Task<IActionResult> Get(int id) => Run(() => _svc.GetByIdAsync(id));
        [HttpGet("machine-types")] public Task<IActionResult> MachineTypes() => Run(() => _svc.GetMachineTypesAsync());
        [HttpGet("lines")] public Task<IActionResult> Lines() => Run(() => _svc.GetLinesAsync());

        [HttpPost] public Task<IActionResult> Create([FromBody] SaveOpMasterDto dto) => Run(() => _svc.CreateAsync(dto, UserName));

        [HttpPut("{id:int}")]
        public Task<IActionResult> Update(int id, [FromBody] SaveOpMasterDto dto)
        {
            dto.OpMasterId = id;
            return Run(() => _svc.UpdateAsync(dto));
        }

        [HttpDelete("{id:int}")] public Task<IActionResult> Delete(int id) => RunVoid(() => _svc.DeleteAsync(id));
    }

    // ---------------------------------------------------------------------
    // Model operations + line setup (machines per operation per line)
    // ---------------------------------------------------------------------
    [ApiController]
    [Route("api/line-setup")]
    public class LineSetupApiController : OpSetupApiBase
    {
        private readonly ILineSetupService _svc;
        public LineSetupApiController(ILineSetupService svc) => _svc = svc;

        // ----- model -> operations -----
        [HttpGet("model-ops/{modelMasterId:int}")]
        public Task<IActionResult> GetModelOps(int modelMasterId) => Run(() => _svc.GetModelOpsAsync(modelMasterId));

        [HttpPost("model-ops")]
        public Task<IActionResult> AddModelOps([FromBody] AddModelOpsDto dto) => RunVoid(() => _svc.AddModelOpsAsync(dto, UserName));

        [HttpPut("model-ops/{mdlOpId:int}")]
        public Task<IActionResult> UpdateModelOp(int mdlOpId, [FromBody] UpdateModelOpDto dto) => RunVoid(() => _svc.UpdateModelOpAsync(mdlOpId, dto));

        [HttpPost("model-ops/{mdlOpId:int}/active")]
        public Task<IActionResult> SetActive(int mdlOpId, [FromQuery] bool active) => RunVoid(() => _svc.SetModelOpActiveAsync(mdlOpId, active));

        [HttpDelete("model-ops/{mdlOpId:int}")]
        public Task<IActionResult> RemoveModelOp(int mdlOpId) => RunVoid(() => _svc.RemoveModelOpAsync(mdlOpId));

        [HttpPost("model-ops/{modelMasterId:int}/reorder")]
        public Task<IActionResult> Reorder(int modelMasterId, [FromBody] List<int> orderedMdlOpIds) =>
            RunVoid(() => _svc.ReorderModelOpsAsync(modelMasterId, orderedMdlOpIds));

        // ----- line -> model -> operation -> machines -----
        [HttpGet("assignments")]
        public Task<IActionResult> Assignments([FromQuery] int? lineId) => Run(() => _svc.GetAssignmentsAsync(lineId));

        [HttpGet("assignments/{asgId:int}/operations/{mdlOpId:int}/available-machines")]
        public Task<IActionResult> Available(int asgId, int mdlOpId) => Run(() => _svc.GetAvailableMachinesAsync(asgId, mdlOpId));

        [HttpPost("machines")]
        public Task<IActionResult> MapMachine([FromBody] MapMachineDto dto) => Run(async () => new { mlomId = await _svc.MapMachineAsync(dto) });

        [HttpDelete("machines/{mlomId:int}")]
        public Task<IActionResult> ReleaseMachine(int mlomId) => RunVoid(() => _svc.ReleaseMachineAsync(mlomId));

        // Scan flow helper: which OP_M_ID does this machine serve right now?
        [HttpGet("machine/{machineId:int}/op-master")]
        public Task<IActionResult> OpForMachine(int machineId) => Run(async () => new { opMasterId = await _svc.GetOpMasterIdForMachineAsync(machineId) });
    }

    // ---------------------------------------------------------------------
    // MVC pages
    // ---------------------------------------------------------------------
    public class OpMasterController : Controller
    {
        public IActionResult Index() => View();
    }

    public class LineSetupController : Controller
    {
        public IActionResult Index() => View();
    }
}
