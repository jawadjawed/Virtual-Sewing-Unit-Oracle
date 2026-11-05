

using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LCDController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;

        public LCDController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpGet("show/{lcdNumber}")]
        public IActionResult ShowLCD(int lcdNumber)
        {
            if (lcdNumber < 1 || lcdNumber > 6)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "LCD number must be between 1 and 6."
                });
            }

            // wwwroot/AndroidControl/LCD
            string folderPath = Path.Combine(
                _environment.WebRootPath,
                "AndroidControl",
                "LCD"
            );

            // wwwroot/AndroidControl/LCD/show_lcd1.bat
            string filePath = Path.Combine(
                folderPath,
                $"show_lcd{lcdNumber}.bat"
            );

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new
                {
                    success = false,
                    message = $"File not found: {filePath}"
                });
            }

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{filePath}\"",
                    WorkingDirectory = folderPath,

                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = new Process
                {
                    StartInfo = startInfo
                };

                process.Start();

                return Ok(new
                {
                    success = true,
                    message = $"LCD {lcdNumber} started."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    innerException = ex.InnerException?.Message
                });
            }
        }
    }
}