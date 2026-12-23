using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using CyberPortal.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CyberPortal.Api.Controllers;

public sealed record EmailSecurityCheckRequest(string Email);

public sealed record EmailSecurityCheckResponse(
    string Email,
    string Domain,
    bool IsValidFormat,
    bool IsGmail,
    string? SuggestedEmail,
    bool HasValidMxRecords,
    IReadOnlyList<string> MxHosts,
    string MailboxStatusNoteEn,
    string MailboxStatusNoteAr,
    string BreachStatus, // "clean" | "breached" | "rate_limited" | "unavailable" | "skipped"
    bool? IsBreached,
    int BreachCount,
    IReadOnlyList<string> Breaches,
    string GoogleDevicesUrl,
    string GoogleSecurityUrl,
    string DevicesPrivacyNoteEn,
    string DevicesPrivacyNoteAr);

[Route("api/v1/email-security")]
public sealed partial class EmailSecurityController(
    ILogger<EmailSecurityController> logger) : BaseApiController
{
    private static readonly HttpClient SharedHttp = CreateHttpClient();

    private static readonly Dictionary<string, string> DomainTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmial.com"] = "gmail.com",
        ["gmal.com"] = "gmail.com",
        ["gmil.com"] = "gmail.com",
        ["gnail.com"] = "gmail.com",
        ["gmaill.com"] = "gmail.com",
        ["gmail.co"] = "gmail.com",
        ["gmail.con"] = "gmail.com",
        ["gmail.cm"] = "gmail.com",
        ["gmail.om"] = "gmail.com",
        ["hotmial.com"] = "hotmail.com",
        ["hotmal.com"] = "hotmail.com",
        ["outlok.com"] = "outlook.com",
        ["outllok.com"] = "outlook.com",
        ["yaho.com"] = "yahoo.com",
        ["yhoo.com"] = "yahoo.com",
        ["yahoo.con"] = "yahoo.com",
        ["iclod.com"] = "icloud.com",
        ["icoud.com"] = "icloud.com"
    };

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CyberPortal-SecurityChecker/1.0");
        return client;
    }

    [GeneratedRegex(@"^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$", RegexOptions.Compiled)]
    private static partial Regex StrictEmailRegex();

    /// <summary>
    /// Privacy-safe email validator: checks syntax, common domain typos, live DNS MX records,
    /// and public data breaches (XposedOrNot). Never stores or logs the checked email address.
    /// </summary>
    [HttpPost("check")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<EmailSecurityCheckResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckEmail([FromBody] EmailSecurityCheckRequest request, CancellationToken ct)
    {
        var raw = (request?.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 255)
        {
            throw new BadRequestException(
                "Please enter a valid email address.",
                "يرجى إدخال بريد إلكتروني صحيح.");
        }

        var isValidFormat = StrictEmailRegex().IsMatch(raw) && MailAddress.TryCreate(raw, out _);
        if (!isValidFormat)
        {
            return Ok(ApiResponse<EmailSecurityCheckResponse>.Ok(new EmailSecurityCheckResponse(
                Email: raw,
                Domain: string.Empty,
                IsValidFormat: false,
                IsGmail: false,
                SuggestedEmail: null,
                HasValidMxRecords: false,
                MxHosts: [],
                MailboxStatusNoteEn: "The email format is invalid. Make sure it follows name@domain.com with no spaces.",
                MailboxStatusNoteAr: "صيغة البريد الإلكتروني غير صحيحة. تأكد أنها بالصيغة name@domain.com بدون مسافات.",
                BreachStatus: "skipped",
                IsBreached: null,
                BreachCount: 0,
                Breaches: [],
                GoogleDevicesUrl: "https://myaccount.google.com/device-activity",
                GoogleSecurityUrl: "https://myaccount.google.com/security",
                DevicesPrivacyNoteEn: "External websites cannot inspect signed-in devices on someone's Google account.",
                DevicesPrivacyNoteAr: "لا يمكن لأي موقع خارجي قراءة عدد الأجهزة المسجّلة على حساب Google لحماية الخصوصية.")));
        }

        var atIdx = raw.IndexOf('@');
        var local = raw[..atIdx];
        var domain = raw[(atIdx + 1)..];
        var isGmail = domain is "gmail.com" or "googlemail.com";

        string? suggestedEmail = DomainTypos.TryGetValue(domain, out var fixedDomain)
            ? $"{local}@{fixedDomain}"
            : null;

        // Run DNS MX lookup and XposedOrNot breach check concurrently
        var mxTask = CheckMxRecordsAsync(domain, ct);
        var breachTask = suggestedEmail is null
            ? CheckXposedOrNotAsync(raw, ct)
            : Task.FromResult(("skipped", (bool?)null, (IReadOnlyList<string>)[]));

        await Task.WhenAll(mxTask, breachTask);

        var (hasMx, mxHosts) = mxTask.Result;
        var (breachStatus, isBreached, breaches) = breachTask.Result;

        var noteEn = suggestedEmail is not null
            ? $"Possible typo detected — did you mean {suggestedEmail}?"
            : hasMx
                ? "Email syntax is valid and the domain has active mail (MX) servers. Note: Google intentionally blocks checking whether a specific Gmail inbox exists without sending an OTP code."
                : "Email syntax looks valid, but no active mail (MX) servers were found for this domain.";

        var noteAr = suggestedEmail is not null
            ? $"يبدو أن هناك خطأ إملائياً في النطاق — هل تقصد {suggestedEmail}؟"
            : hasMx
                ? "صيغة البريد صحيحة والنطاق يملك خوادم بريد فعّالة (MX). ملاحظة: Google تمنع فحص وجود صندوق Gmail معيّن من الخارج بدون إرسال رمز تحقق (OTP)."
                : "صيغة البريد صحيحة، لكن لم يُعثر على خوادم بريد (MX) فعّالة لهذا النطاق.";

        var result = new EmailSecurityCheckResponse(
            Email: raw,
            Domain: domain,
            IsValidFormat: true,
            IsGmail: isGmail,
            SuggestedEmail: suggestedEmail,
            HasValidMxRecords: hasMx,
            MxHosts: mxHosts,
            MailboxStatusNoteEn: noteEn,
            MailboxStatusNoteAr: noteAr,
            BreachStatus: breachStatus,
            IsBreached: isBreached,
            BreachCount: breaches.Count,
            Breaches: breaches,
            GoogleDevicesUrl: "https://myaccount.google.com/device-activity",
            GoogleSecurityUrl: "https://myaccount.google.com/security",
            DevicesPrivacyNoteEn: "For privacy and security, Google never allows external websites to see how many devices are signed into a Gmail account. Use Google's official link to check your own devices.",
            DevicesPrivacyNoteAr: "لحماية الخصوصية، لا تسمح Google لأي موقع خارجي بمعرفة عدد الأجهزة المسجّلة على حساب Gmail. استخدم الرابط الرسمي أدناه لفحص أجهزتك الحقيقية.");

        return Ok(ApiResponse<EmailSecurityCheckResponse>.Ok(result, "Email security check completed."));
    }

    private async Task<(bool HasMx, IReadOnlyList<string> Hosts)> CheckMxRecordsAsync(string domain, CancellationToken ct)
    {
        try
        {
            var url = $"https://dns.google/resolve?name={Uri.EscapeDataString(domain)}&type=MX";
            using var res = await SharedHttp.GetAsync(url, ct);
            if (!res.IsSuccessStatusCode)
                return (false, []);

            using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("Status", out var statusEl) || statusEl.GetInt32() != 0)
                return (false, []);

            if (!doc.RootElement.TryGetProperty("Answer", out var answers) || answers.ValueKind != JsonValueKind.Array)
                return (false, []);

            var hosts = new List<string>();
            foreach (var ans in answers.EnumerateArray())
            {
                if (!ans.TryGetProperty("type", out var typeEl) || typeEl.GetInt32() != 15)
                    continue;
                var data = ans.TryGetProperty("data", out var dataEl) ? dataEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(data))
                    continue;

                var parts = data.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var host = parts[^1].TrimEnd('.');
                if (!string.IsNullOrWhiteSpace(host) && !hosts.Contains(host, StringComparer.OrdinalIgnoreCase))
                {
                    hosts.Add(host);
                }
                if (hosts.Count >= 3) break;
            }

            return (hosts.Count > 0, hosts);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "DNS MX lookup failed.");
            return (false, []);
        }
    }

    private async Task<(string Status, bool? IsBreached, IReadOnlyList<string> Breaches)> CheckXposedOrNotAsync(
        string email,
        CancellationToken ct)
    {
        try
        {
            var url = $"https://api.xposedornot.com/v1/check-email/{Uri.EscapeDataString(email)}";
            using var res = await SharedHttp.GetAsync(url, ct);

            if (res.StatusCode == HttpStatusCode.NotFound)
                return ("clean", false, []);

            if (res.StatusCode == (HttpStatusCode)429)
                return ("rate_limited", null, []);

            if (!res.IsSuccessStatusCode)
            {
                logger.LogWarning("XposedOrNot returned HTTP {Status}.", (int)res.StatusCode);
                return ("unavailable", null, []);
            }

            using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            if (root.TryGetProperty("Error", out var errEl) &&
                !string.IsNullOrWhiteSpace(errEl.GetString()))
            {
                var errText = errEl.GetString()!;
                if (errText.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    return ("clean", false, []);
                return ("unavailable", null, []);
            }

            var list = new List<string>();
            if (root.TryGetProperty("breaches", out var breachesEl) && breachesEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in breachesEl.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var s = item.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                    }
                    else if (item.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var inner in item.EnumerateArray())
                        {
                            if (inner.ValueKind == JsonValueKind.String)
                            {
                                var s = inner.GetString();
                                if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                            }
                        }
                    }
                }
            }

            var distinct = list.Distinct(StringComparer.OrdinalIgnoreCase).Take(40).ToList();
            return distinct.Count > 0
                ? ("breached", true, distinct)
                : ("clean", false, []);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "XposedOrNot breach lookup failed.");
            return ("unavailable", null, []);
        }
    }
}
