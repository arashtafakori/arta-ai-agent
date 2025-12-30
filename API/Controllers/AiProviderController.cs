using Microsoft.AspNetCore.Mvc;
using Application;
using Domain;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Api;
using Microsoft.AspNetCore.Authorization;
using API.ChronicleClientService;
using Artasoft.Utils.Application;
using Microsoft.Extensions.Hosting;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController] 
    [Route("api/v1/ai-providers")]
    [Authorize]
    public class AiProviderController : ControllerBase
    {
        private readonly AiProviderService _service;
        private readonly IChronicleClient _chronicleClient;
        private readonly IHostEnvironment _hostingEnvironment;

        public AiProviderController(AiProviderService service, IChronicleClient chronicleClient, IHostEnvironment hostingEnvironment)
        {
            _service = service;
            _chronicleClient = chronicleClient;
            _hostingEnvironment = hostingEnvironment;
        }

        [HttpGet("provider-types")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAiProviderTypes()
        {
            var path = Path.Combine(_hostingEnvironment.ContentRootPath, "wwwroot", "assets", "ai-provider-services.json");
            if (!System.IO.File.Exists(path))
            {
                return NotFound();
            }

            var json = await System.IO.File.ReadAllTextAsync(path);
            var providers = JsonSerializer.Deserialize<object>(json);
            return Ok(providers);
        }

        [HttpGet]
        public ActionResult<ApiResponse<List<AiProviderDto>>> Get()
        {
            var items = _service.List().ToList();
            var list = items.Select(a => new AiProviderDto
            {
                Id = a.Id,
                Provider = a.Provider,
                Name = a.Name,
                Configuration = a.Configuration,
                IsEnabled = a.IsEnabled,
                Order = a.Order,
                VersionId = a.VersionId,
                UpdatedAt = a.UpdatedAt
            }).ToList();

            return Ok(new ApiResponse<List<AiProviderDto>>
            {
                Success = true,
                Data = list,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpGet("{id}")]
        public ActionResult<ApiResponse<AiProviderDto>> GetById(string id)
        {
            var a = _service.GetById(id, throwIfNotFound: true);
            var dto = new AiProviderDto
            {
                Id = a.Id,
                Provider = a.Provider,
                Name = a.Name,
                Configuration = a.Configuration,
                IsEnabled = a.IsEnabled,
                Order = a.Order,
                VersionId = a.VersionId,
                UpdatedAt = a.UpdatedAt
            };

            return Ok(new ApiResponse<AiProviderDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPost]
        public ActionResult<ApiResponse<AiProviderDto>> Create([FromBody] CreateAiProviderRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Provider))
                return BadRequest(new ApiResponse<AiProviderDto> { Success = false, Data = null, Error = new ApiError { Code = "ValidationError", Message = "Name and Provider are required" }, Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier } });

            var a = _service.Create(request.Provider!, request.Name!, request.Configuration, request.IsEnabled, request.Order);
            var dto = new AiProviderDto
            {
                Id = a.Id,
                Provider = a.Provider,
                Name = a.Name,
                Configuration = a.Configuration,
                IsEnabled = a.IsEnabled,
                Order = a.Order,
                VersionId = a.VersionId,
                UpdatedAt = a.UpdatedAt
            };

            return CreatedAtAction(nameof(Get), new { }, new ApiResponse<AiProviderDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPut]
        public ActionResult<ApiResponse<AiProviderDto>> Update([FromBody] UpdateAiProviderRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return BadRequest(new ApiResponse<AiProviderDto>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ValidationError", Message = "Id is required" },
                    Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            _service.UpdateInfo(request.Id!, request.Provider, request.Name, request.Configuration, request.IsEnabled, request.Order);
            var updated = _service.GetById(request.Id!);
            var dto = updated == null ? null : new AiProviderDto
            {
                Id = updated.Id,
                Provider = updated.Provider,
                Name = updated.Name,
                Configuration = updated.Configuration,
                IsEnabled = updated.IsEnabled,
                Order = updated.Order,
                VersionId = updated.VersionId,
                UpdatedAt = updated.UpdatedAt
            };

            return Ok(new ApiResponse<AiProviderDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpDelete("{id}")]
        public ActionResult<ApiResponse<object>> Delete(string id)
        {
            _service.Delete(id);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = null,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpGet("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<List<ChronicleDraftDto>>>> ListDrafts(string id)
        {
            var a = _service.GetById(id, throwIfNotFound: true);
            var drafts = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.AiProvider, id);
            var ordered = drafts.Where(d => d.IsDraft).OrderByDescending(d => d.CreatedAt).ToList();

            var results = ordered.Select(d => new ChronicleDraftDto
            {
                Id = d.Id,
                DataJson = d.DataJson,
                CreatedAt = d.CreatedAt,
                CreatedBy = d.CreatedBy,
                MediaReferences = new List<API.MediaClientService.MediaReferenceDto>()
            }).ToList();

            return Ok(new ApiResponse<List<ChronicleDraftDto>>
            {
                Success = true,
                Data = results,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpDelete("{id}/drafts/{draftId}")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDraft(string id, string draftId)
        {
            var a = _service.GetById(id, throwIfNotFound: true);
            var result = await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpDelete("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDrafts(string id)
        {
            var a = _service.GetById(id, throwIfNotFound: true);
            var result = await _chronicleClient.DeleteDraftsAsync(DomainObjectsNames.AiProvider, id);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }
    }
}
