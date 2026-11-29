using Microsoft.AspNetCore.Identity;

namespace OLAF.Identity.Users;

public class ApplicationUser : IdentityUser
{
	public bool MustChangePassword { get; set; }
}
