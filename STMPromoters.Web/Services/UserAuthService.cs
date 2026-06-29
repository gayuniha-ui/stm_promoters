using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;

namespace STMPromoters.Web.Services;

public class UserAuthService
{
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _db;

    public UserAuthService(IConfiguration configuration, AppDbContext db)
    {
        _configuration = configuration;
        _db = db;
    }

    public TimeSpan AccessTokenLifetime => TimeSpan.FromMinutes(Math.Clamp(_configuration.GetValue<int?>("Jwt:AccessTokenMinutes") ?? 30, 15, 30));

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(Math.Clamp(_configuration.GetValue<int?>("Jwt:RefreshTokenDays") ?? 30, 7, 30));

    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2-SHA256$210000${Base64UrlEncode(salt)}${Base64UrlEncode(hash)}";
    }

    public bool VerifyPassword(string password, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256" || !int.TryParse(parts[1], out var iterations))
            return false;

        var salt = Base64UrlDecode(parts[2]);
        var expected = Base64UrlDecode(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public string HashSecret(string secret)
    {
        var key = Encoding.UTF8.GetBytes(GetSigningKey());
        return Base64UrlEncode(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(secret)));
    }

    public async Task<TokenPair> IssueTokensAsync(AppUser user, HttpContext httpContext)
    {
        var accessTokenId = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;
        var accessToken = CreateAccessToken(user, accessTokenId, now);
        var refreshToken = Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        var token = new UserAuthToken
        {
            UserId = user.Id,
            RefreshTokenHash = HashSecret(refreshToken),
            AccessTokenId = accessTokenId,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenLifetime),
            IpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
            DeviceInfo = httpContext.Request.Headers.UserAgent.ToString()
        };

        _db.UserAuthTokens.Add(token);
        user.LastLoginAt = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        await _db.SaveChangesAsync();

        return new TokenPair(accessToken, refreshToken, DateTime.UtcNow.Add(AccessTokenLifetime), token.Id);
    }

    public ClaimsPrincipal? ValidateAccessToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var parts = token.Split('.');
        if (parts.Length != 3)
            return null;

        var signed = $"{parts[0]}.{parts[1]}";
        var expectedSignature = Base64UrlEncode(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(GetSigningKey()),
            Encoding.UTF8.GetBytes(signed)));

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedSignature), Encoding.UTF8.GetBytes(parts[2])))
            return null;

        var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        var exp = root.GetProperty("exp").GetInt64();
        if (DateTimeOffset.FromUnixTimeSeconds(exp) <= DateTimeOffset.UtcNow)
            return null;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, root.GetProperty("sub").GetString() ?? string.Empty),
            new(ClaimTypes.Name, root.GetProperty("name").GetString() ?? string.Empty),
            new(ClaimTypes.Role, root.GetProperty("role").GetString() ?? "Buyer"),
            new("jti", root.GetProperty("jti").GetString() ?? string.Empty)
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
    }

    public async Task<AppUser?> GetCurrentUserAsync(HttpContext httpContext)
    {
        var principal = ValidateAccessToken(ExtractBearerToken(httpContext));
        var idText = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idText, out var userId)
            ? await _db.Users.FirstOrDefaultAsync(x => x.Id == userId && x.AccountStatus != "Deleted")
            : null;
    }

    public static string? ExtractBearerToken(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? header["Bearer ".Length..].Trim()
            : null;
    }

    public static bool IsValidMobile(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value.Trim(), @"^(\+91[\-\s]?)?[0-9]{10}$");

    public static bool IsStrongPassword(string value) =>
        value.Length >= 8
        && value.Any(char.IsUpper)
        && value.Any(char.IsLower)
        && value.Any(char.IsDigit)
        && value.Any(ch => !char.IsLetterOrDigit(ch));

    public string CreateOtpHash(string mobile, string otp) => HashSecret($"{NormalizeMobile(mobile)}:{otp}");

    public static string NormalizeMobile(string mobile)
    {
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        return digits.Length > 10 && digits.StartsWith("91", StringComparison.Ordinal) ? digits[^10..] : digits;
    }

    private string CreateAccessToken(AppUser user, string tokenId, DateTimeOffset now)
    {
        var header = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
        var payload = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new
        {
            sub = user.Id.ToString(),
            name = user.Name,
            role = user.UserType,
            jti = tokenId,
            iat = now.ToUnixTimeSeconds(),
            exp = now.Add(AccessTokenLifetime).ToUnixTimeSeconds()
        }));
        var signed = $"{header}.{payload}";
        var signature = Base64UrlEncode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(GetSigningKey()), Encoding.UTF8.GetBytes(signed)));
        return $"{signed}.{signature}";
    }

    private string GetSigningKey()
    {
        var configured = _configuration["Jwt:SigningKey"];
        if (!string.IsNullOrWhiteSpace(configured) && configured.Length >= 32)
            return configured;

        return _configuration["AdminPanel:Password"] ?? "development-only-change-this-stm-promoters-key";
    }

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }
}

public sealed record TokenPair(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt, Guid SessionId);
