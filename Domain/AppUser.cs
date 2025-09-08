using Microsoft.AspNetCore.Identity;

namespace AuthService.Domain
{
    public class AppUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
