using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Services;
using ZXing;
using ZXing.Common;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [Route("api/machines")]
    [ApiController]
    [Authorize(Roles = "Admin,Operations")]
    public class MachinesApiController : ControllerBase
    {
        private readonly IMachineService _service;
        private readonly ILogger<MachinesApiController> _logger;

        public MachinesApiController(IMachineService service, ILogger<MachinesApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetPaged([FromQuery] MachineFilterDto filter) =>
            Ok(await _service.GetPagedAsync(filter));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result is null ? NotFound() : Ok(result);
        }

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public Task<IActionResult> Create([FromBody] CreateMachineDto dto) =>
            ExecuteAsync(async () =>
            {
                var result = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = result.MachineId }, result);
            });

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public Task<IActionResult> Update(int id, [FromBody] UpdateMachineDto dto) =>
            ExecuteAsync(async () =>
            {
                if (id != dto.MachineId) return BadRequest(new { message = "ID mismatch", error = "ID mismatch" });
                return Ok(await _service.UpdateAsync(dto));
            });

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public Task<IActionResult> Delete(int id) =>
            ExecuteAsync(async () =>
            {
                await _service.DeleteAsync(id);
                return NoContent();
            });

        [HttpGet("validate-tag")]
        public async Task<IActionResult> ValidateTagNo([FromQuery] string tagNo, [FromQuery] int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
                return BadRequest(new { error = "Tag number is required" });

            var result = await _service.ValidateTagNoAsync(tagNo, excludeId);

            return result.IsValid
                ? Ok(new { valid = true })
                : Ok(new { valid = false, message = result.ErrorMessage, existingMachine = result.ExistingMachine });
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchAll(
            [FromQuery] string term,
            [FromQuery] int? typeId = null,
            [FromQuery] int? brandId = null)
        {
            if (string.IsNullOrWhiteSpace(term))
                return BadRequest(new { error = "Search term is required" });

            var results = (await _service.SearchAllAsync(term, typeId, brandId)).ToList();
            return Ok(new { items = results, totalCount = results.Count, isSearchResult = true });
        }

        [HttpGet("{id:int}/card")]
        public Task<IActionResult> GetMachineBarcode(int id) =>
            ExecuteAsync(async () =>
            {
                var machine = await _service.GetByIdAsync(id);
                if (machine is null) return NotFound(new { error = "Machine not found" });

                if (string.IsNullOrWhiteSpace(machine.MachineTagno))
                    return BadRequest(new { error = "Machine has no tag number" });

                return Ok(new
                {
                    machine.MachineId,
                    machine.MachineName,
                    machine.MachineModel,
                    machine.MachineTagno,
                    machine.MachineCategory,
                    machine.TypeName,
                    machine.BrandName,
                    Barcode = Convert.ToBase64String(GenerateBarcode(machine.MachineTagno))
                });
            });

        private static byte[] GenerateBarcode(string data)
        {
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions { Height = 200, Width = 800, Margin = 0, PureBarcode = true }
            };

            var pixelData = writer.Write(data);

            using var bitmap = new SkiaSharp.SKBitmap(
                pixelData.Width, pixelData.Height, SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Premul);
            System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmap.GetPixels(), pixelData.Pixels.Length);

            using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        }

        private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message, error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message, error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Machine operation failed");
                const string message = "Something went wrong. Please try again.";
                return StatusCode(500, new { message, error = message });
            }
        }
    }
}