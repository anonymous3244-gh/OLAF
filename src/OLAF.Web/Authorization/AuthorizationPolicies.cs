namespace OLAF.Web.Authorization;

public static class AuthorizationPolicies
{
	public const string Administrator = "Administrator";
	public const string Manager = "Manager";
	public const string CleaningStaff = "CleaningStaff";
	public const string CleaningStaffOrManager = "CleaningStaffOrManager";
	public const string MustChangePassword = "MustChangePassword";
}