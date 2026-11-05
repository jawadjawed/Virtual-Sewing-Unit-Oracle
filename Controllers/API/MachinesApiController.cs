

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Drawing;
using System.Drawing.Imaging;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Services;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;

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
        public async Task<IActionResult> GetPaged([FromQuery] MachineFilterDto filter)
        {
            var result = await _service.GetPagedAsync(filter);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<IActionResult> Create([FromBody] CreateMachineDto dto)
        {
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.MachineId }, result);
        }

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateMachineDto dto)
        {
            if (id != dto.MachineId) return BadRequest("ID mismatch");
            var result = await _service.UpdateAsync(dto);
            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
        [HttpGet("validate-tag")]
        public async Task<IActionResult> ValidateTagNo([FromQuery] string tagNo, [FromQuery] int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
            {
                return BadRequest(new { error = "Tag number is required" });
            }

            var result = await _service.ValidateTagNoAsync(tagNo, excludeId);

            if (!result.IsValid)
            {
                return Ok(new
                {
                    valid = false,
                    message = result.ErrorMessage,
                    existingMachine = result.ExistingMachine
                });
            }

            return Ok(new { valid = true });
        }

        [HttpGet("{id:int}/card")]
        public async Task<IActionResult> GetMachineBarcode(int id)
        {
            try
            {
                _logger.LogInformation("Generating card for machine ID: {Id}", id);

                var machine = await _service.GetByIdAsync(id);
                if (machine == null)
                {
                    _logger.LogWarning("Machine not found: {Id}", id);
                    return NotFound(new { error = "Machine not found" });
                }

                // Generate barcode
                byte[] barcodeImage;
                try
                {
                    barcodeImage = GenerateBarcode(machine.MachineTagno.ToString());
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to generate barcode for machine {Id}", id);
                    return StatusCode(500, new { error = "Failed to generate barcode" });
                }

                var barcodeBase64 = Convert.ToBase64String(barcodeImage);
               
                _logger.LogInformation("Successfully generated card for machine ID: {Id}", id);

                return Ok(new
                {
                    machine.MachineId,
                    machine.MachineName,
                    machine.MachineModel,
                    machine.MachineTagno,
                    machine.MachineCategory,
                    machine.TypeName,
                    machine.BrandName,
                    Barcode = barcodeBase64
                });
            }   
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetMachineBarcode for ID {Id}", id);
                return StatusCode(500, new { error = ex.Message });
            }
        }

       
        [HttpGet("search")]
        public async Task<IActionResult> SearchAll(
    [FromQuery] string term,
    [FromQuery] int? typeId = null,
    [FromQuery] int? brandId = null)
        {
            if (string.IsNullOrWhiteSpace(term))
                return BadRequest(new { error = "Search term is required" });

            var results = await _service.SearchAllAsync(term, typeId, brandId);
            return Ok(new
            {
                items = results,
                totalCount = results.Count(),
                isSearchResult = true
            });
        }
        //private byte[] GenerateBarcode(string data)
        //{
        //    try
        //    {
        //        var writer = new BarcodeWriterPixelData
        //        {
        //            Format = BarcodeFormat.CODE_128,
        //            Options = new EncodingOptions
        //            {
        //                Height = 200,
        //                Width = 800,
        //                Margin = 0,
        //                PureBarcode = true
        //            }
        //        };

        //        var pixelData = writer.Write(data);

        //        using var bitmap = new Bitmap(
        //            pixelData.Width,
        //            pixelData.Height,
        //            PixelFormat.Format32bppRgb);

        //        var bitmapData = bitmap.LockBits(
        //            new Rectangle(0, 0, pixelData.Width, pixelData.Height),
        //            ImageLockMode.WriteOnly,
        //            PixelFormat.Format32bppRgb);

        //        try
        //        {
        //            System.Runtime.InteropServices.Marshal.Copy(
        //                pixelData.Pixels,
        //                0,
        //                bitmapData.Scan0,
        //                pixelData.Pixels.Length);
        //        }
        //        finally
        //        {
        //            bitmap.UnlockBits(bitmapData);
        //        }

        //        using var ms = new MemoryStream();
        //        bitmap.Save(ms, ImageFormat.Png);

        //        return ms.ToArray();
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Barcode generation failed for data: {Data}", data);
        //        throw;
        //    }
        //}
        private byte[] GenerateBarcode(string data)
        {
            try
            {
                var writer = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.CODE_128,
                    Options = new EncodingOptions
                    {
                        Height = 200,
                        Width = 800,
                        Margin = 0,
                        PureBarcode = true
                    }
                };

                var pixelData = writer.Write(data); // BGRA32 byte[] from ZXing

                using var bitmap = new SkiaSharp.SKBitmap(pixelData.Width, pixelData.Height, SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Premul);
                System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmap.GetPixels(), pixelData.Pixels.Length);

                using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
                using var encoded = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
                using var ms = new MemoryStream();
                encoded.SaveTo(ms);
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Barcode generation failed for data: {Data}", data);
                throw;
            }
        }
    }
}