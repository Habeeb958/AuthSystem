using AuthService.Domain;

namespace AuthService.Services
{
    public interface IJwtTokenService
    {
        string CreateToken(AppUser user);
    }
}
