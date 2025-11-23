// ServiceAccountController.cs
// Handles upload and download of Google Cloud service account JSON keys.

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.IO;
using System.Threading.Tasks;
using Artasoft.Utils.Api;
using Microsoft.AspNetCore.Http;
using API.ChronicleClientService;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/ai-agents")]
    [Authorize]
    public class ServiceAccountController : ControllerBase
    {
        private readonly string _filesFolder;

        public ServiceAccountController()
        {
            // Ensure the files folder exists relative to the application base path.
            var basePath = Directory.GetCurrentDirectory();
            _filesFolder = Path.Combine(basePath, "files");
            if (!Directory.Exists(_filesFolder))
            {
                Directory.CreateDirectory(_filesFolder);
            }
        }

        /// <summary>
        /// Upload a service account JSON key. The client must provide the file under the "file" form field.
        /// The filename is expected to be the renamed key (e.g., key12345678901234567890.json).
        /// </summary>
        [HttpPost("upload-service-account-key")]
        public async Task<ActionResult<ApiResponse<object>>> UploadServiceAccountKey([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ValidationError", Message = "File is required" },
                    Meta = new ApiMeta { Timestamp = System.DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            var filePath = Path.Combine(_filesFolder, file.FileName);
            try
            {
                using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ServerError", Message = ex.Message },
                    Meta = new ApiMeta { Timestamp = System.DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = null,
                Error = null,
                Meta = new ApiMeta { Timestamp = System.DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        /// <summary>
        /// Download a previously uploaded service account JSON key.
        /// </summary>
        [HttpGet("download-service-account-key/{fileName}")]
        public async Task<ActionResult> DownloadServiceAccountKey(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return BadRequest();
            }

            var filePath = Path.Combine(_filesFolder, fileName);
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(bytes, "application/json", fileName);
        }
    }
}
