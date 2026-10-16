using System.Security.Claims;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Auth.Dtos;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class AuthController : ControllerBase
{
    private const string RefreshTokenCookieName = "betre.crm.refreshToken";
    private readonly IAuthService _auth;
    private readonly IAuditWriter _audit;
    private readonly IEmailSender _email;
    private readonly ILoginLockoutService _loginLockout;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService auth,
        IAuditWriter audit,
        IEmailSender email,
        ILoginLockoutService loginLockout,
        ILogger<AuthController> logger)
    {
        _auth = auth;
        _audit = audit;
        _email = email;
        _loginLockout = loginLockout;
        _logger = logger;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var lockout = await _loginLockout.GetStatusAsync(request.Email ?? string.Empty, ct);
        if (lockout.IsLocked)
        {
            _logger.LogWarning(
                "Blocked login attempt for identifier {IdentifierFingerprint} from {RemoteIp}",
                lockout.IdentifierFingerprint,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            return LoginTemporarilyUnavailable();
        }

        var result = await _auth.LoginAsync(request, ct);

        if (result is null)
        {
            var failure = await _loginLockout.RegisterFailureAsync(
                request.Email ?? string.Empty,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                ct);

            if (failure.IsLocked)
            {
                _logger.LogWarning(
                    "Login identifier {IdentifierFingerprint} entered lockout level {LockoutLevel}",
                    failure.IdentifierFingerprint,
                    failure.LockoutLevel);

                await _audit.WriteAsync(new AuditWriteRequest(
                    Action: AuditActions.LoginBlocked,
                    EntityType: "Auth",
                    EntityId: failure.IdentifierFingerprint,
                    MetadataJson: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        lockoutLevel = failure.LockoutLevel,
                        durationMinutes = (int)Math.Ceiling(failure.LockoutDuration.TotalMinutes)
                    })), ct);

                return LoginTemporarilyUnavailable();
            }

            return Unauthorized(new ApiError(
                status: StatusCodes.Status401Unauthorized,
                message: "Invalid credentials",
                code: "invalid_credentials",
                requestId: HttpContext.GetRequestId(),
            traceId: HttpContext.TraceIdentifier));
        }

        await _loginLockout.ClearAsync(request.Email ?? string.Empty, ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.Login,
            EntityType: "Auth",
            EntityId: result.Response.User.Id.ToString(),
            ActorUserId: result.Response.User.Id,
            ActorEmail: result.Response.User.Email), ct);

        SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAt);

        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var refreshToken = Request.Cookies[RefreshTokenCookieName];
        var result = await _auth.RefreshAsync(refreshToken ?? "", ct);

        if (result is null)
        {
            ClearRefreshTokenCookie();
            return Unauthorized(new ApiError(
                status: StatusCodes.Status401Unauthorized,
                message: "Invalid refresh token",
                code: "invalid_refresh_token",
                requestId: HttpContext.GetRequestId(),
                traceId: HttpContext.TraceIdentifier));
        }

        SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAt);
        return Ok(result.Response);
    }

    private ObjectResult LoginTemporarilyUnavailable() =>
        StatusCode(StatusCodes.Status429TooManyRequests, new ApiError(
            status: StatusCodes.Status429TooManyRequests,
            message: "Unable to authenticate at this time",
            code: "authentication_temporarily_unavailable",
            requestId: HttpContext.GetRequestId(),
            traceId: HttpContext.TraceIdentifier));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await _auth.RequestPasswordResetAsync(request, ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        if (await _auth.ResetPasswordAsync(request, ct))
            return NoContent();

        return BadRequest(new ApiError(
            status: StatusCodes.Status400BadRequest,
            message: "O link de redefinição é inválido ou expirou.",
            code: "invalid_password_reset_token",
            requestId: HttpContext.GetRequestId(),
            traceId: HttpContext.TraceIdentifier));
    }

    [Authorize]
    [HttpPost("email-change-request")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestEmailChange(
        [FromBody] EmailChangeRequest request,
        CancellationToken ct)
    {
        var requestedEmail = request.RequestedEmail?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(requestedEmail)
            || !System.Net.Mail.MailAddress.TryCreate(requestedEmail, out _))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["requestedEmail"] = ["Informe um e-mail válido."]
            }));
        }

        var currentEmail = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue("email")
            ?? string.Empty;
        var userName = User.FindFirstValue(ClaimTypes.Name)
            ?? User.FindFirstValue("name")
            ?? currentEmail;

        if (string.Equals(currentEmail, requestedEmail, StringComparison.OrdinalIgnoreCase))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["requestedEmail"] = ["O novo e-mail deve ser diferente do atual."]
            }));
        }

        await _email.SendEmailChangeRequestAsync(
            userName,
            currentEmail,
            requestedEmail,
            request.Reason?.Trim(),
            ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EmailChangeRequest,
            EntityType: "User",
            EntityId: User.FindFirstValue(ClaimTypes.NameIdentifier),
            MetadataJson: System.Text.Json.JsonSerializer.Serialize(new
            {
                requestedEmailDomain = requestedEmail.Split('@')[1],
                requested = true
            })), ct);

        return NoContent();
    }

    [HttpPost("request-access")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> RequestAccess([FromBody] AccessRequest request, CancellationToken ct)
    {
        await _auth.RequestAccessAsync(request, ct);
        return Accepted();
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var refreshToken = Request.Cookies[RefreshTokenCookieName];
        await _auth.RevokeRefreshTokenAsync(refreshToken ?? "", ct);
        ClearRefreshTokenCookie();

        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized();

        var user = await _auth.GetCurrentUserAsync(id, ct);
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpGet("admin-check")]
    [Authorize(Roles = AuthRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AdminCheck(CancellationToken ct)
    {
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.AdminCheck,
            EntityType: "Auth",
            EntityId: User.FindFirstValue(ClaimTypes.NameIdentifier)), ct);

        return NoContent();
    }

    private CookieOptions RefreshCookieOptions(DateTimeOffset? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = "/api/v1/auth",

        IsEssential = true,
        Expires = expiresAt,
    };

    private void SetRefreshTokenCookie(string refreshToken, DateTime expiresAt) =>
        Response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken,
            RefreshCookieOptions(new DateTimeOffset(expiresAt)));

    private void ClearRefreshTokenCookie() =>
        Response.Cookies.Delete(RefreshTokenCookieName, RefreshCookieOptions());
}
