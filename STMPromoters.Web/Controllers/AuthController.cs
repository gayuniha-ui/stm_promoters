using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;

namespace STMPromoters.Web.Controllers;

[ApiController]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserAuthService _auth;
    private readonly InMemoryRateLimiter _rateLimiter;
    private readonly EmailOtpSender _emailSender;

    public AuthController(AppDbContext db, UserAuthService auth, InMemoryRateLimiter rateLimiter, EmailOtpSender emailSender)
    {
        _db = db;
        _auth = auth;
        _rateLimiter = rateLimiter;
        _emailSender = emailSender;
    }

    [HttpPost("/auth/signup")]
    public async Task<IActionResult> Signup(SignupRequest request)
    {
        if (!Allow("signup", 8)) return TooMany("Too many signup attempts. Please try again later.");
        await EnsureSignupSchemaAsync();
        var email = NormalizeEmail(request.Email);
        if (!new EmailAddressAttribute().IsValid(email)) return BadRequest(new { error = "Valid email is required." });
        if (await _db.Users.AnyAsync(x => x.Email == email)) return Conflict(new { error = "An account already exists with this email." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Name is required." });
        if (string.IsNullOrWhiteSpace(request.MobileNumber)) return BadRequest(new { error = "Mobile number is required." });
        if (!UserAuthService.IsValidMobile(request.MobileNumber)) return BadRequest(new { error = "Enter a valid 10-digit mobile number." });
        var mobile = UserAuthService.NormalizeMobile(request.MobileNumber);
        if (await _db.Users.AnyAsync(x => x.MobileNumber == mobile || x.MobileNumber == request.MobileNumber.Trim()))
            return Conflict(new { error = "An account already exists with this mobile number." });
        if (request.Password != request.ConfirmPassword) return BadRequest(new { error = "Password and confirm password do not match." });
        if (!UserAuthService.IsStrongPassword(request.Password)) return BadRequest(new { error = "Password must be 8+ characters with upper, lower, number, and special character." });

        try
        {
            var user = new AppUser
            {
                Name = request.Name.Trim(),
                Email = email,
                MobileNumber = mobile,
                PasswordHash = _auth.HashPassword(request.Password),
                EmailVerified = true,
                AccountStatus = "Active",
                UserType = "Buyer"
            };

            _db.Users.Add(user);
            _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleName = "Buyer" });
            await _db.SaveChangesAsync();

            var tokens = await _auth.IssueTokensAsync(user, HttpContext);
            return Ok(ToAuthResponse(user, tokens, "Signup successful."));
        }
        catch (DbUpdateException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Unable to create account. Database error: {GetRootMessage(ex)}" });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Unable to create account: {GetRootMessage(ex)}" });
        }
    }

    [HttpPost("/auth/login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!Allow("login", 8)) return TooMany("Too many login attempts. Please try again later.");
        await EnsureSignupSchemaAsync();
        var user = await FindUserByIdentifierAsync(request.Email);
        if (user is null || user.AccountStatus is "Deleted" or "Blocked") return Unauthorized(new { error = "Invalid login credentials." });
        if (user.LockoutUntil.HasValue && user.LockoutUntil > DateTime.UtcNow) return StatusCode(StatusCodes.Status423Locked, new { error = "Account is temporarily locked." });

        if (!_auth.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts += 1;
            if (user.FailedLoginAttempts >= 5) user.LockoutUntil = DateTime.UtcNow.AddMinutes(15);
            await LogAsync(user.Id, "login_failed", "Invalid password");
            await _db.SaveChangesAsync();
            return Unauthorized(new { error = "Password is incorrect.", passwordResetAvailable = true });
        }

        if (!user.EmailVerified) user.EmailVerified = true;
        user.AccountStatus = "Active";
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        var tokens = await _auth.IssueTokensAsync(user, HttpContext);
        await LogAsync(user.Id, "login_success", null);
        await _db.SaveChangesAsync();
        return Ok(ToAuthResponse(user, tokens, "Login successful."));
    }

    [HttpGet("/auth/me")]
    public async Task<IActionResult> Me()
    {
        var user = await RequireUserAsync();
        return user is null ? Unauthorized() : Ok(UserDto.From(user));
    }

    [HttpPost("/auth/send-email-otp")]
    public async Task<IActionResult> SendEmailOtp(EmailOnlyRequest request)
    {
        await Task.CompletedTask;
        return StatusCode(StatusCodes.Status410Gone, new { error = "Email OTP verification is disabled right now." });
        /*
        if (!Allow("send-email-otp", 5)) return TooMany("Too many OTP requests. Please try again later.");
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Email == NormalizeEmail(request.Email));
        if (user is not null)
        {
            await CreateAndSendEmailOtpAsync(user, "signup");
            await LogAsync(user.Id, "email_otp_sent", "signup");
            await _db.SaveChangesAsync();
        }
        return Ok(new { message = "If the email exists, an OTP will be sent." });
        */
    }

    [HttpPost("/auth/resend-email-otp")]
    public async Task<IActionResult> ResendEmailOtp(EmailOnlyRequest request)
    {
        await Task.CompletedTask;
        return StatusCode(StatusCodes.Status410Gone, new { error = "Email OTP verification is disabled right now." });
        /*
        if (!Allow("resend-email-otp", 5)) return TooMany("Too many OTP requests. Please try again later.");
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Email == NormalizeEmail(request.Email));
        if (user is null) return Ok(new { message = "If the email exists, an OTP will be sent." });
        var latest = await LatestOtpAsync(user.Id, "signup");
        if (latest is not null)
        {
            if (latest.ResendCount >= 3) return BadRequest(new { error = "Maximum OTP resend attempts reached." });
            if (latest.LastSentAt.HasValue && latest.LastSentAt.Value.AddSeconds(60) > DateTime.UtcNow) return BadRequest(new { error = "Please wait 60 seconds before resending OTP." });
            latest.ResendCount += 1;
        }
        await CreateAndSendEmailOtpAsync(user, "signup");
        await _db.SaveChangesAsync();
        return Ok(new { message = "OTP sent if the email exists." });
        */
    }

    [HttpPost("/auth/verify-email-otp")]
    public async Task<IActionResult> VerifyEmailOtp(VerifyEmailOtpRequest request)
    {
        await Task.CompletedTask;
        return StatusCode(StatusCodes.Status410Gone, new { error = "Email OTP verification is disabled right now." });
        /*
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Email == NormalizeEmail(request.Email));
        if (user is null) return BadRequest(new { error = "Invalid or expired OTP." });
        var ok = await VerifyOtpAsync(user, request.Otp, "signup");
        if (!ok) return BadRequest(new { error = "Invalid or expired OTP." });
        user.EmailVerified = true;
        user.AccountStatus = "Active";
        user.UpdatedAt = DateTime.UtcNow;
        await LogAsync(user.Id, "email_verified", null);
        await _db.SaveChangesAsync();
        var tokens = await _auth.IssueTokensAsync(user, HttpContext);
        return Ok(ToAuthResponse(user, tokens, "Email verified successfully."));
        */
    }

    [HttpPost("/auth/forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailOnlyRequest request)
    {
        if (!Allow("forgot-password", 5)) return TooMany("Too many password reset requests. Please try again later.");
        await EnsureSignupSchemaAsync();
        var user = await FindUserByIdentifierAsync(request.Email);
        if (user is not null && user.AccountStatus is not ("Deleted" or "Blocked"))
        {
            var sent = await CreateAndSendEmailOtpAsync(user, "reset");
            if (!sent)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Email OTP could not be sent because SMTP mail is not configured or failed. Please configure Smtp settings and try again." });

            await LogAsync(user.Id, "password_reset_otp_sent", null);
            await _db.SaveChangesAsync();
        }

        return Ok(new { message = "If the account exists, a reset OTP will be sent to the registered email address." });
    }

    [HttpPost("/auth/verify-reset-otp")]
    public async Task<IActionResult> VerifyResetOtp(VerifyEmailOtpRequest request)
    {
        await EnsureSignupSchemaAsync();
        var user = await FindUserByIdentifierAsync(request.Email);
        if (user is null) return BadRequest(new { error = "Invalid or expired OTP." });
        var ok = await VerifyOtpAsync(user, request.Otp, "reset", markVerified: false);
        await _db.SaveChangesAsync();
        return ok ? Ok(new { message = "OTP verified." }) : BadRequest(new { error = "Invalid or expired OTP." });
    }

    [HttpPost("/auth/reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        await EnsureSignupSchemaAsync();
        if (request.NewPassword != request.ConfirmPassword) return BadRequest(new { error = "Password and confirm password do not match." });
        if (!UserAuthService.IsStrongPassword(request.NewPassword)) return BadRequest(new { error = "Password must be 8+ characters with upper, lower, number, and special character." });

        var user = await FindUserByIdentifierAsync(request.Email);
        if (user is null) return BadRequest(new { error = "Invalid or expired OTP." });
        var ok = await VerifyOtpAsync(user, request.Otp, "reset");
        if (!ok)
        {
            await _db.SaveChangesAsync();
            return BadRequest(new { error = "Invalid or expired OTP." });
        }

        user.PasswordHash = _auth.HashPassword(request.NewPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        user.UpdatedAt = DateTime.UtcNow;
        await LogAsync(user.Id, "password_reset", null);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Password changed successfully. Please sign in with your new password." });
    }

    [HttpPost("/auth/refresh-token")]
    public async Task<IActionResult> RefreshToken(RefreshTokenRequest request)
    {
        var hash = _auth.HashSecret(request.RefreshToken);
        var existing = await _db.UserAuthTokens.Include(x => x.User)
            .FirstOrDefaultAsync(x => x.RefreshTokenHash == hash && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow);
        if (existing?.User is null) return Unauthorized(new { error = "Invalid refresh token." });
        existing.RevokedAt = DateTime.UtcNow;
        existing.LastUsedAt = DateTime.UtcNow;
        var tokens = await _auth.IssueTokensAsync(existing.User, HttpContext);
        await _db.SaveChangesAsync();
        return Ok(ToAuthResponse(existing.User, tokens, "Token refreshed."));
    }

    [HttpPost("/auth/logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        var hash = _auth.HashSecret(request.RefreshToken);
        var token = await _db.UserAuthTokens.FirstOrDefaultAsync(x => x.RefreshTokenHash == hash && x.RevokedAt == null);
        if (token is not null)
        {
            token.RevokedAt = DateTime.UtcNow;
            await LogAsync(token.UserId, "logout", "Current device");
            await _db.SaveChangesAsync();
        }
        return Ok(new { success = true });
    }

    [HttpPost("/auth/logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        await _db.UserAuthTokens.Where(x => x.UserId == user.Id && x.RevokedAt == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, DateTime.UtcNow));
        await LogAsync(user.Id, "logout_all", null);
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPost("/auth/change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        if (!_auth.VerifyPassword(request.CurrentPassword, user.PasswordHash)) return BadRequest(new { error = "Current password is incorrect." });
        if (!UserAuthService.IsStrongPassword(request.NewPassword)) return BadRequest(new { error = "Password must be 8+ characters with upper, lower, number, and special character." });
        user.PasswordHash = _auth.HashPassword(request.NewPassword);
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPost("/auth/delete-account-request")]
    public async Task<IActionResult> DeleteAccountRequest()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        user.DeleteRequestedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPost("/auth/google")]
    public IActionResult GoogleRemoved() => StatusCode(StatusCodes.Status410Gone, new { error = "Google sign in has been removed. Use Email + Password login." });

    [HttpPost("/auth/verify-mobile-otp")]
    [HttpPost("/auth/resend-otp")]
    public IActionResult MobileOtpRemoved() => StatusCode(StatusCodes.Status410Gone, new { error = "Mobile OTP has been removed. Use Email OTP verification." });

    private async Task<bool> CreateAndSendEmailOtpAsync(AppUser user, string purpose)
    {
        var otp = Random.Shared.Next(100000, 999999).ToString();
        var sent = await _emailSender.SendOtpAsync(user.Email, otp, purpose);
        if (!sent) return false;

        _db.EmailOtps.Add(new EmailOtp
        {
            UserId = user.Id,
            Email = user.Email,
            OtpHash = _auth.HashSecret($"{NormalizeEmail(user.Email)}:{purpose}:{otp}"),
            Purpose = purpose,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            LastSentAt = DateTime.UtcNow
        });
        return true;
    }

    private async Task<bool> VerifyOtpAsync(AppUser user, string otpValue, string purpose, bool markVerified = true)
    {
        var otp = await LatestOtpAsync(user.Id, purpose);
        if (otp is null || otp.ExpiresAt < DateTime.UtcNow || otp.Attempts >= 5 || otp.VerifiedAt.HasValue) return false;
        otp.Attempts += 1;
        var expected = _auth.HashSecret($"{NormalizeEmail(user.Email)}:{purpose}:{otpValue}");
        if (otp.OtpHash != expected) return false;
        if (markVerified) otp.VerifiedAt = DateTime.UtcNow;
        return true;
    }

    private async Task<EmailOtp?> LatestOtpAsync(Guid userId, string purpose) =>
        await _db.EmailOtps.Where(x => x.UserId == userId && x.Purpose == purpose && x.VerifiedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();

    private bool Allow(string action, int limit)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return _rateLimiter.Allow($"{action}:{ip}", limit, TimeSpan.FromMinutes(5));
    }

    private ObjectResult TooMany(string error) => StatusCode(StatusCodes.Status429TooManyRequests, new { error });

    private async Task<AppUser?> RequireUserAsync() => await _auth.GetCurrentUserAsync(HttpContext);

    private async Task EnsureSignupSchemaAsync()
    {
        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS users (
                id uuid PRIMARY KEY,
                name varchar(150) NOT NULL,
                mobilenumber varchar(30) NOT NULL,
                email varchar(250) NOT NULL,
                passwordhash text NOT NULL,
                profileimage varchar(500),
                usertype varchar(30) NOT NULL DEFAULT 'Buyer',
                accountstatus varchar(30) NOT NULL DEFAULT 'Active',
                emailverified boolean NOT NULL DEFAULT true,
                failedloginattempts integer NOT NULL DEFAULT 0,
                lockoutuntil timestamptz,
                lastloginat timestamptz,
                deleterequestedat timestamptz,
                createdat timestamptz NOT NULL DEFAULT now(),
                updatedat timestamptz NOT NULL DEFAULT now()
            );
            ALTER TABLE users ADD COLUMN IF NOT EXISTS name varchar(150) NOT NULL DEFAULT '';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS mobilenumber varchar(30);
            ALTER TABLE users ADD COLUMN IF NOT EXISTS email varchar(250) NOT NULL DEFAULT '';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS passwordhash text;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS profileimage varchar(500);
            ALTER TABLE users ADD COLUMN IF NOT EXISTS usertype varchar(30) NOT NULL DEFAULT 'Buyer';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS accountstatus varchar(30) NOT NULL DEFAULT 'Active';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS emailverified boolean NOT NULL DEFAULT true;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS failedloginattempts integer NOT NULL DEFAULT 0;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS lockoutuntil timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS lastloginat timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS deleterequestedat timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS createdat timestamptz NOT NULL DEFAULT now();
            ALTER TABLE users ADD COLUMN IF NOT EXISTS updatedat timestamptz NOT NULL DEFAULT now();
            ALTER TABLE users ALTER COLUMN accountstatus SET DEFAULT 'Active';
            ALTER TABLE users ALTER COLUMN emailverified SET DEFAULT true;

            CREATE TABLE IF NOT EXISTS user_roles (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                rolename varchar(40) NOT NULL,
                createdat timestamptz NOT NULL DEFAULT now()
            );

            CREATE TABLE IF NOT EXISTS user_auth_tokens (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                refreshtokenhash text NOT NULL,
                accesstokenid varchar(100) NOT NULL,
                expiresat timestamptz NOT NULL,
                revokedat timestamptz,
                lastusedat timestamptz,
                deviceinfo varchar(250),
                ipaddress varchar(64),
                createdat timestamptz NOT NULL DEFAULT now()
            );

            CREATE TABLE IF NOT EXISTS email_otps (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                email varchar(250) NOT NULL,
                otphash text NOT NULL,
                purpose varchar(40) NOT NULL,
                expiresat timestamptz NOT NULL,
                attempts integer NOT NULL DEFAULT 0,
                resendcount integer NOT NULL DEFAULT 0,
                lastsentat timestamptz,
                verifiedat timestamptz,
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_email_otps_userid ON email_otps (userid);
            CREATE INDEX IF NOT EXISTS ix_email_otps_email ON email_otps (email);
            CREATE INDEX IF NOT EXISTS ix_email_otps_expiresat ON email_otps (expiresat);
            CREATE INDEX IF NOT EXISTS ix_email_otps_purpose ON email_otps (purpose);
        ");
    }

    private async Task LogAsync(Guid? userId, string eventType, string? details)
    {
        _db.SecurityAuditLogs.Add(new SecurityAuditLog { UserId = userId, EventType = eventType, Details = details, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await Task.CompletedTask;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task<AppUser?> FindUserByIdentifierAsync(string identifier)
    {
        var value = identifier.Trim();
        if (UserAuthService.IsValidMobile(value))
        {
            var mobile = UserAuthService.NormalizeMobile(value);
            return await _db.Users.FirstOrDefaultAsync(x => x.MobileNumber == mobile || x.MobileNumber == value);
        }

        var email = NormalizeEmail(value);
        return await _db.Users.FirstOrDefaultAsync(x => x.Email == email);
    }

    private static string GetRootMessage(Exception ex)
    {
        while (ex.InnerException is not null) ex = ex.InnerException;
        return ex.Message;
    }

    private static object ToAuthResponse(AppUser user, TokenPair tokens, string message) => new
    {
        message,
        accessToken = tokens.AccessToken,
        refreshToken = tokens.RefreshToken,
        accessTokenExpiresAt = tokens.AccessTokenExpiresAt,
        sessionId = tokens.SessionId,
        user = UserDto.From(user)
    };

    public sealed record SignupRequest([Required] string Name, [Required] string Email, [Required] string MobileNumber, [Required] string Password, [Required] string ConfirmPassword);
    public sealed record LoginRequest([Required] string Email, [Required] string Password);
    public sealed record EmailOnlyRequest([Required] string Email);
    public sealed record VerifyEmailOtpRequest([Required] string Email, [Required] string Otp);
    public sealed record ResetPasswordRequest([Required] string Email, [Required] string Otp, [Required] string NewPassword, [Required] string ConfirmPassword);
    public sealed record RefreshTokenRequest([Required] string RefreshToken);
    public sealed record ChangePasswordRequest([Required] string CurrentPassword, [Required] string NewPassword);
}

public sealed record UserDto(Guid Id, string Name, string Email, string? MobileNumber, string? ProfileImage, string UserType, string AccountStatus, bool EmailVerified, DateTime CreatedAt, DateTime? LastLoginAt)
{
    public static UserDto From(AppUser user) => new(user.Id, user.Name, user.Email, user.MobileNumber, user.ProfileImage, user.UserType, user.AccountStatus, user.EmailVerified, user.CreatedAt, user.LastLoginAt);
}
