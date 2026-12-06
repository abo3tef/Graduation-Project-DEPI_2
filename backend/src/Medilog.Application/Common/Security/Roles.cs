namespace Medilog.Application.Common.Security;

/// <summary>
/// Role names used by the application, so that a typo cannot silently disable an access check.
/// </summary>
public static class Roles
{
    public const string Doctor = "Doctor";

    public const string Secretary = "Secretary";

    public const string Admin = "Admin";
}
