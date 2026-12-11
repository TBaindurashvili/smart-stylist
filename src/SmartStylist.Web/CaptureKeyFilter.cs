using System.Security.Cryptography;
using System.Text;

namespace SmartStylist.Web;

/// <summary>
/// Lets a request through only with the X-Capture-Key header equal to Captures:ApiKey. With no key configured the
/// endpoint is closed, so a forgotten setting never leaves it open.
/// </summary>
public sealed class CaptureKeyFilter(string? apiKey) : IEndpointFilter
{
    public const string Header = "X-Capture-Key";

    private readonly byte[]? _key = string.IsNullOrWhiteSpace(apiKey) ? null : Encoding.UTF8.GetBytes(apiKey);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (_key is null)
        {
            return Results.Problem("Captures are off: set Captures:ApiKey with dotnet user-secrets (see README).", statusCode: 503);
        }

        var sent = context.HttpContext.Request.Headers[Header].ToString();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), _key)
            ? await next(context)
            : Results.Unauthorized();
    }
}
