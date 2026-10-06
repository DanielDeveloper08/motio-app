using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using VehicleCare.Application.Auth;
using VehicleCare.Application.Common;
using VehicleCare.Domain.Entities;
using VehicleCare.Infrastructure.Persistence;

namespace VehicleCare.Infrastructure.Auth;

public sealed class AuthService(UserManager<IdentityAccount> users, AppDbContext db, IOptions<JwtOptions> options,
    TimeProvider clock, IValidator<RegisterRequest> registerValidator, IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator) : IAuthService
{
    public async Task<SessionDto> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);
        var email = request.Email.Trim();
        var account = new IdentityAccount { Id = Guid.NewGuid(), Email = email, UserName = email };
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        IdentityResult result;
        try { result = await users.CreateAsync(account, request.Password); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new AppException(409, "email_unavailable", "No se puede registrar este correo. Intenta iniciar sesión."); }
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code.StartsWith("Duplicate", StringComparison.Ordinal)))
                throw new AppException(409, "email_unavailable", "No se puede registrar este correo. Intenta iniciar sesión.");
            throw new AppException(400, "invalid_account", "Revisa el correo y utiliza una contraseña de al menos 12 caracteres.");
        }
        var profile = new User(account.Id, request.TimeZone, clock.GetUtcNow());
        db.Profiles.Add(profile);
        var session = await IssueAsync(account, profile, ct);
        await transaction.CommitAsync(ct);
        return session;
    }

    public async Task<SessionDto> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var account = await users.FindByEmailAsync(request.Email.Trim());
        if (account is null || await users.IsLockedOutAsync(account)) throw InvalidCredentials();
        if (!await users.CheckPasswordAsync(account, request.Password))
        {
            await users.AccessFailedAsync(account);
            throw InvalidCredentials();
        }
        await users.ResetAccessFailedCountAsync(account);
        var profile = await db.Profiles.SingleAsync(u => u.Id == account.Id, ct);
        return await IssueAsync(account, profile, ct);
    }

    public async Task<SessionDto> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);
        var hash = Hash(request.RefreshToken);
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var session = await db.RefreshSessions.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null) throw ExpiredSession();
        // Atomic claim prevents two concurrent refreshes from both rotating the same token.
        var changed = await db.RefreshSessions.Where(s => s.Id == session.Id && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);
        if (changed != 1) throw ExpiredSession();
        var account = await users.FindByIdAsync(session.UserId.ToString());
        if (account is null || await users.IsLockedOutAsync(account)) throw ExpiredSession();
        var profile = await db.Profiles.SingleAsync(u => u.Id == account.Id, ct);
        var result = await IssueAsync(account, profile, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);
        var hash = Hash(request.RefreshToken);
        var now = clock.GetUtcNow();
        await db.RefreshSessions.Where(s => s.TokenHash == hash && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);
    }

    private async Task<SessionDto> IssueAsync(IdentityAccount account, User profile, CancellationToken ct)
    {
        var config = options.Value;
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(config.AccessMinutes);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(config.Issuer, config.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()), new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())],
            now.UtcDateTime, expires.UtcDateTime, credentials);
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshSessions.Add(new RefreshSession { UserId = account.Id, TokenHash = Hash(refresh), ExpiresAt = now.AddDays(config.RefreshDays) });
        await db.SaveChangesAsync(ct);
        return new SessionDto(new JwtSecurityTokenHandler().WriteToken(token), refresh, expires,
            new UserDto(account.Id, account.Email!, profile.TimeZone, profile.Currency));
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static AppException InvalidCredentials() => new(401, "invalid_credentials", "Correo o contraseña incorrectos, o cuenta temporalmente bloqueada.");
    private static AppException ExpiredSession() => new(401, "session_expired", "Tu sesión venció. Inicia sesión nuevamente.");
}
