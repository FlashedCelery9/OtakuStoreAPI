using MediatR;
using Microsoft.AspNetCore.Identity;
using OtakuStoreAPI.DTO_s;
using OtakuStoreAPI.Models;

namespace OtakuStoreAPI.Features.Auth.Commands;

public record RegisterCMD(RegisterDto Dto) : IRequest<IdentityResult>;

public class RegisterCommandHandler(UserManager<AppUser> _userManager) : IRequestHandler<RegisterCMD, IdentityResult>
{
    public async Task<IdentityResult> Handle(RegisterCMD request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        var user = new AppUser()
        {
            Email = dto.Email.Trim(),
            UserName = dto.Username.Trim(),
            Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim(),
        };
        return await _userManager.CreateAsync(user, dto.Password);
    }
}
