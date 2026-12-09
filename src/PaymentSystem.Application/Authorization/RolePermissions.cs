using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Application.Authorization;

// Which permissions each role gets. They are written into the JWT at login.
public static class RolePermissions
{
    private static readonly IReadOnlyDictionary<UserRole, string[]> map = new Dictionary<UserRole, string[]>
    {
        [UserRole.Admin] = new[]
        {
            Permissions.PaymentsView,
            Permissions.PaymentsProcess,
            Permissions.ProvidersManage
        },
        [UserRole.User] = new[]
        {
            Permissions.PaymentsCreate,
            Permissions.PaymentsView
        }
    };

    public static IReadOnlyList<string> GetPermissions(UserRole role)
        => map.TryGetValue(role, out var permissions) ? permissions : Array.Empty<string>();
}
