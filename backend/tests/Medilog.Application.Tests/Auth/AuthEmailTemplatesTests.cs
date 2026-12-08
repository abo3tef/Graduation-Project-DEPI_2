using System.Net;
using Medilog.Application.Features.Auth;

namespace Medilog.Application.Tests.Auth;

public sealed class AuthEmailTemplatesTests
{
    [Fact]
    public void Verification_html_encodes_dynamic_values_and_includes_both_languages()
    {
        const string link = "https://medilog.test/verify-email?token=abc&email=user%40example.test";

        var html = AuthEmailTemplates.VerificationHtmlBody(
            "<img src=x onerror=alert(1)>",
            link,
            TimeSpan.FromHours(24));

        Assert.Contains("&lt;img", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img src=x", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://medilog.test/verify-email?token=abc&amp;email=", html, StringComparison.Ordinal);
        Assert.Contains("Verify email", html, StringComparison.Ordinal);
        Assert.Contains("24 hour(s)", html, StringComparison.Ordinal);

        var decodedHtml = WebUtility.HtmlDecode(html);
        Assert.Contains("تأكيد البريد الإلكتروني", decodedHtml, StringComparison.Ordinal);
        Assert.Contains("24 ساعة", decodedHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void Password_reset_html_uses_its_own_action_and_safety_message()
    {
        var html = AuthEmailTemplates.ResetHtmlBody(
            "Medilog User",
            "https://medilog.test/reset-password?token=abc",
            TimeSpan.FromMinutes(60));

        Assert.Contains("Reset password", html, StringComparison.Ordinal);
        Assert.Contains("Your password will not change", html, StringComparison.Ordinal);
        Assert.Contains("إعادة تعيين كلمة المرور", WebUtility.HtmlDecode(html), StringComparison.Ordinal);
        Assert.Contains("لن تتغير كلمة مرورك", WebUtility.HtmlDecode(html), StringComparison.Ordinal);
    }
}
