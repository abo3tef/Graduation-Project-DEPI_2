using System.Text.Encodings.Web;

namespace Medilog.Application.Features.Auth;

/// <summary>
/// The bilingual HTML and plain-text transactional emails sent by authentication use cases.
/// </summary>
/// <remarks>
/// Emails contain the one-time link and the approved expiry, never a password or a password hash.
/// Dynamic values are HTML-encoded before being inserted in the HTML alternative (AGENTS.md §5).
/// </remarks>
internal static class AuthEmailTemplates
{
    public const string VerificationSubject = "Verify your Medilog email | تأكيد بريدك الإلكتروني";

    public const string ResetSubject = "Reset your Medilog password | إعادة تعيين كلمة المرور";

    public static string VerificationBody(string fullName, string link, TimeSpan lifetime) =>
        $"""
        Hello {fullName},

        Confirm your Medilog email address:
        {link}

        The link expires in {Describe(lifetime)} and can be used once.
        If you did not create a Medilog account, ignore this email.

        مرحبًا {fullName}،

        أكّد بريدك الإلكتروني في Medilog من خلال الرابط أعلاه.
        الرابط صالح لمدة {DescribeArabic(lifetime)}، ويمكن استخدامه مرة واحدة فقط.
        إذا لم تنشئ حسابًا، يمكنك تجاهل هذه الرسالة.
        """;

    public static string VerificationHtmlBody(string fullName, string link, TimeSpan lifetime) =>
        BuildHtml(
            fullName,
            link,
            lifetime,
            "Verify your email address",
            "أكّد بريدك الإلكتروني",
            "One last step: confirm your email address to activate your Medilog account.",
            "باقي خطوة واحدة: أكّد بريدك الإلكتروني لتفعيل حسابك في Medilog.",
            "Verify email",
            "تأكيد البريد الإلكتروني",
            "If you did not create a Medilog account, you can safely ignore this email.",
            "إذا لم تنشئ حسابًا في Medilog، يمكنك تجاهل هذه الرسالة.");

    public static string ResetBody(string fullName, string link, TimeSpan lifetime) =>
        $"""
        Hello {fullName},

        Choose a new Medilog password:
        {link}

        The link expires in {Describe(lifetime)} and can be used once.
        If you did not ask to reset your password, ignore this email; your password stays unchanged.

        مرحبًا {fullName}،

        استخدم الرابط أعلاه لاختيار كلمة مرور جديدة لحساب Medilog.
        الرابط صالح لمدة {DescribeArabic(lifetime)}، ويمكن استخدامه مرة واحدة فقط.
        إذا لم تطلب تغيير كلمة المرور، تجاهل الرسالة وستظل كلمة مرورك كما هي.
        """;

    public static string ResetHtmlBody(string fullName, string link, TimeSpan lifetime) =>
        BuildHtml(
            fullName,
            link,
            lifetime,
            "Reset your password",
            "أعد تعيين كلمة المرور",
            "Use the secure link below to choose a new password for your Medilog account.",
            "استخدم الرابط الآمن أدناه لاختيار كلمة مرور جديدة لحسابك في Medilog.",
            "Reset password",
            "إعادة تعيين كلمة المرور",
            "If you did not request a password reset, ignore this email. Your password will not change.",
            "إذا لم تطلب إعادة تعيين كلمة المرور، تجاهل الرسالة. لن تتغير كلمة مرورك.");

    private static string BuildHtml(
        string fullName,
        string link,
        TimeSpan lifetime,
        string englishHeading,
        string arabicHeading,
        string englishDescription,
        string arabicDescription,
        string englishAction,
        string arabicAction,
        string englishSafetyNote,
        string arabicSafetyNote)
    {
        var encodedName = HtmlEncoder.Default.Encode(fullName);
        var encodedLink = HtmlEncoder.Default.Encode(link);
        var encodedExpiry = HtmlEncoder.Default.Encode(Describe(lifetime));
        var encodedArabicExpiry = HtmlEncoder.Default.Encode(DescribeArabic(lifetime));

        return $$"""
            <!doctype html>
            <html lang="en" dir="ltr">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <meta name="color-scheme" content="light">
              <title>{{HtmlEncoder.Default.Encode(englishHeading)}}</title>
            </head>
            <body style="margin:0;padding:0;background-color:#f2f6fa;font-family:Arial,Helvetica,sans-serif;color:#17324d;">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;">
                {{HtmlEncoder.Default.Encode(englishDescription)}} · {{HtmlEncoder.Default.Encode(arabicDescription)}}
              </div>
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f2f6fa;">
                <tr>
                  <td align="center" style="padding:32px 14px;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:600px;background-color:#ffffff;border:1px solid #e3eaf0;border-radius:16px;overflow:hidden;">
                      <tr>
                        <td align="center" style="padding:28px 24px;background-color:#123b5d;color:#ffffff;">
                          <div style="font-size:24px;font-weight:700;letter-spacing:1px;">MEDILOG</div>
                          <div style="margin-top:7px;font-size:13px;color:#c9e6e5;" dir="rtl">رعاية صحية منظمة، في مكان واحد</div>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:32px 34px 18px;">
                          <div style="font-size:14px;line-height:1.7;color:#52677b;">Hello {{encodedName}},</div>
                          <h1 style="margin:8px 0 12px;font-size:25px;line-height:1.35;color:#123b5d;">{{HtmlEncoder.Default.Encode(englishHeading)}}</h1>
                          <p style="margin:0;font-size:15px;line-height:1.8;color:#52677b;">{{HtmlEncoder.Default.Encode(englishDescription)}}</p>

                          <div lang="ar" dir="rtl" style="margin-top:24px;text-align:right;">
                            <div style="font-size:14px;line-height:1.8;color:#52677b;">مرحبًا {{encodedName}}،</div>
                            <h2 style="margin:7px 0 10px;font-size:21px;line-height:1.5;color:#123b5d;">{{HtmlEncoder.Default.Encode(arabicHeading)}}</h2>
                            <p style="margin:0;font-size:15px;line-height:1.9;color:#52677b;">{{HtmlEncoder.Default.Encode(arabicDescription)}}</p>
                          </div>

                          <table role="presentation" cellspacing="0" cellpadding="0" border="0" align="center" style="margin:28px auto 22px;">
                            <tr>
                              <td align="center" bgcolor="#0b9b8e" style="border-radius:8px;">
                                <a href="{{encodedLink}}" style="display:inline-block;padding:14px 26px;color:#ffffff;text-decoration:none;font-size:15px;font-weight:700;line-height:1.6;border-radius:8px;">
                                  {{HtmlEncoder.Default.Encode(englishAction)}}<br>
                                  <span lang="ar" dir="rtl">{{HtmlEncoder.Default.Encode(arabicAction)}}</span>
                                </a>
                              </td>
                            </tr>
                          </table>

                          <p style="margin:0;text-align:center;font-size:13px;line-height:1.8;color:#64788a;">
                            This link expires in <strong>{{encodedExpiry}}</strong> and can only be used once.
                          </p>
                          <p lang="ar" dir="rtl" style="margin:4px 0 0;text-align:center;font-size:13px;line-height:1.8;color:#64788a;">
                            الرابط صالح لمدة <strong>{{encodedArabicExpiry}}</strong> ويُستخدم مرة واحدة فقط.
                          </p>

                          <div style="height:1px;margin:24px 0;background-color:#e8eef3;"></div>
                          <p style="margin:0;font-size:13px;line-height:1.8;color:#718396;">{{HtmlEncoder.Default.Encode(englishSafetyNote)}}</p>
                          <p lang="ar" dir="rtl" style="margin:6px 0 0;font-size:13px;line-height:1.9;color:#718396;">{{HtmlEncoder.Default.Encode(arabicSafetyNote)}}</p>
                        </td>
                      </tr>
                      <tr>
                        <td align="center" style="padding:18px 24px;background-color:#f8fafc;border-top:1px solid #e8eef3;">
                          <div style="font-size:12px;line-height:1.7;color:#8191a0;">Medilog · Smart Medical Records Platform</div>
                          <div lang="ar" dir="rtl" style="font-size:12px;line-height:1.7;color:#8191a0;">Medilog · منصة السجلات الطبية الذكية</div>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string Describe(TimeSpan lifetime) =>
        lifetime.TotalHours >= 1 && lifetime.TotalMinutes % 60 == 0
            ? $"{(int)lifetime.TotalHours} hour(s)"
            : $"{(int)lifetime.TotalMinutes} minute(s)";

    private static string DescribeArabic(TimeSpan lifetime) =>
        lifetime.TotalHours >= 1 && lifetime.TotalMinutes % 60 == 0
            ? $"{(int)lifetime.TotalHours} ساعة"
            : $"{(int)lifetime.TotalMinutes} دقيقة";
}
