using System.Security.Claims;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.CommercialRecords;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/attachments")]
public sealed class AttachmentsController : ControllerBase
{

    private const long MaxRequestSizeBytes = AttachmentPolicy.MaxFileSizeBytes + (1024 * 1024);

    private readonly ICommercialRecordService _service;

    public AttachmentsController(ICommercialRecordService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.AttachmentsRead)]
    [HttpGet("policy")]
    [ProducesResponseType(typeof(AttachmentPolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public IActionResult GetPolicy() =>
        Ok(new AttachmentPolicyDto(
            AttachmentPolicy.MaxFileSizeBytes,
            AttachmentPolicy.AllowedExtensions,
            AttachmentPolicy.AllowedContentTypes));

    [Authorize(Policy = Capabilities.AttachmentsRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AttachmentMetadataDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] AttachmentMetadataListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAttachmentMetadataAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.AttachmentsWrite)]
    [HttpPost("metadata")]
    [ProducesResponseType(typeof(AttachmentMetadataDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateMetadata(AttachmentMetadataCreateRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var result = await _service.CreateAttachmentMetadataAsync(userId, request, ct);
        return Created($"/api/v1/attachments?entityType={result.entityType}&entityId={result.entityId}", result);
    }

    [Authorize(Policy = Capabilities.AttachmentsWrite)]
    [HttpPost("upload")]
    [RequestSizeLimit(MaxRequestSizeBytes)]
    [ProducesResponseType(typeof(AttachmentMetadataDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Upload(
        [FromForm] string entityType,
        [FromForm] Guid entityId,
        IFormFile file,
        [FromForm] string? externalReference,
        [FromForm] string? notes,
        CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        if (file is null || file.Length <= 0)
        {
            return BadRequest(new ApiError(
                status: StatusCodes.Status400BadRequest,
                message: "Arquivo obrigatorio.",
                code: "attachment_invalid_file",
                propertyName: nameof(file),
                requestId: HttpContext.GetRequestId(),
                traceId: HttpContext.TraceIdentifier));
        }

        if (file.Length > AttachmentPolicy.MaxFileSizeBytes)
        {
            return BadRequest(new ApiError(
                status: StatusCodes.Status400BadRequest,
                message: $"Arquivo maior que o limite de {AttachmentPolicy.MaxFileSizeBytes / (1024 * 1024)} MB.",
                code: "attachment_too_large",
                propertyName: nameof(file),
                requestId: HttpContext.GetRequestId(),
                traceId: HttpContext.TraceIdentifier));
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);

        var result = await _service.UploadAttachmentAsync(userId, new AttachmentUploadRequest(
            entityType,
            entityId,
            file.FileName,
            file.ContentType,
            buffer.ToArray(),
            externalReference,
            notes), ct);

        return Created($"/api/v1/attachments/{result.id}/content", result);
    }

    [Authorize(Policy = Capabilities.AttachmentsDownload)]
    [HttpGet("{id:guid}/content")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var content = await _service.OpenAttachmentForDownloadAsync(id, ct);
        if (content is null)
            return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "no-store";
        Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
        {
            FileNameStar = content.FileName,
        }.ToString();

        return File(content.Content, content.ContentType);
    }
}
