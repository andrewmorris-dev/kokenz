namespace Kokenz.Shared.Services;

public static class FormFactorExtensions
{
    public static bool IsWebHost(this IFormFactor formFactor)
    {
        ArgumentNullException.ThrowIfNull(formFactor);

        var value = formFactor.GetFormFactor();
        return string.Equals(value, "Web", StringComparison.OrdinalIgnoreCase)
               || string.Equals(value, "WebAssembly", StringComparison.OrdinalIgnoreCase);
    }
}
