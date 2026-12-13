using ECommerce.Infrastructure.Identity;

namespace ECommerce.API.Identity;

public interface ITokenService
{
    string CreateToken(ApplicationUser user);
}
