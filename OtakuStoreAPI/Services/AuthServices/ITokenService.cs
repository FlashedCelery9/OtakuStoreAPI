using OtakuStoreAPI.Models;

namespace OtakuStoreAPI.Services.AuthServices;

public interface ITokenService
{
    Task<AccessTokenResult> CreateAccessTokenAsync(
        AppUser user,
        CancellationToken cancellationToken = default);
}

public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);