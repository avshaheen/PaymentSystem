namespace PaymentSystem.Application.Authorization;

// Each constant is registered as a policy with the same name: [Authorize(Permissions.PaymentsCreate)]
public static class Permissions
{
    public const string PaymentsCreate      = "Payments.Create";
    public const string PaymentsView        = "Payments.View";
    public const string PaymentsProcess     = "Payments.Process";
    public const string ProvidersManage     = "Providers.Manage";
}

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
}

public static class CustomClaimTypes
{
    public const string Permission = "permission";
    public const string Role = "role";
}
