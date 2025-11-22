// FileManagerController.cs
// Handles uploading and downloading of generic files (e.g., Google Cloud service account keys).

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading.Tasks;
using Artasoft.Utils.Api;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/file-manager")]
    [Authorize]
    public class FileManagerController : ControllerBase
    {
        private readonly string _filesFolder;

        public FileManagerController()
        {
            var basePath = Directory.GetCurrentDirectory();
            _filesFolder = Path.Combine(basePath, "files");
            if (!Directory.Exists(_filesFolder))
            {
                Directory.CreateDirectory(_filesFolder);
            }
        }

        /// <summary>
        /// Upload a file. The server will store the file with the client-provided filename in ./files.
        /// Returns the filename so the client can reference it later.
        /// </summary>
        [HttpPost("upload")]
        public async Task<ActionResult<ApiResponse<object>>> Upload([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ValidationError", Message = "File is required" },
                    Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            // Use the original filename from the client
            var fileName = file.FileName;
            var filePath = Path.Combine(_filesFolder, fileName);
            
            try
            {
                using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ServerError", Message = ex.Message },
                    Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            // Return the filename so the client can reference it later
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = new { fileName = fileName },
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        /// <summary>
        /// Download a previously uploaded file.
        /// </summary>
        [HttpGet("download/{fileName}")]
        public async Task<ActionResult> Download(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return BadRequest();

            var filePath = Path.Combine(_filesFolder, fileName);
            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var bytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(bytes, "application/json", fileName);
        }
    }
}
