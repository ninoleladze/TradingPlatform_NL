using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class EmailService
{
    private const string NavyDark   = "#10233F";
    private const string TealAccent = "#0F6B4E";
    private const string TealBg     = "#EAF7F1";
    private const string TealBorder = "#B9E8D3";
    private const string AmberAccent = "#B8563A";
    private const string AmberBg    = "#FBEDE7";
    private const string AmberBorder = "#F0C3AE";
    private const string BodyBg     = "#F5F6F8";
    private const string CardBorder = "#E4E7EC";
    private const string TextPrimary = "#10233F";
    private const string TextSecondary = "#6B7280";
    private const string FontStack  = "-apple-system,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

    private readonly string _host;
    private readonly int _port;
    private readonly string _username;
    private readonly string _password;
    private readonly string _fromName;
    private readonly string _fromAddress;

    public EmailService(IConfiguration config)
    {
        _host = config["Smtp:Host"] ?? "smtp.gmail.com";
        _port = int.Parse(config["Smtp:Port"] ?? "587");
        _username = config["Smtp:Username"] ?? string.Empty;
        _password = config["Smtp:Password"] ?? string.Empty;
        _fromName = config["Smtp:FromName"] ?? "TradingPlatform";
        // Relays such as Brevo log in with one address but send from a separately verified one.
        var from = config["Smtp:FromAddress"];
        _fromAddress = string.IsNullOrWhiteSpace(from) ? _username : from;
    }

    public bool SendEmail(string toEmail, string toName, string subject, string htmlBody, string textBody, int retries = 2)
    {
        if (string.IsNullOrWhiteSpace(_username) || string.IsNullOrWhiteSpace(_password))
            return false; // SMTP not configured: callers fall back to console output

        for (int attempt = 0; attempt <= retries; attempt++)
        {
            try
            {
                var message = BuildMessage(toEmail, toName, subject, htmlBody, textBody);
                using var client = new SmtpClient();
                client.Connect(_host, _port, SecureSocketOptions.StartTls);
                client.Authenticate(_username, _password);
                client.Send(message);
                client.Disconnect(true);
                LoggerService.Info($"Email sent to {toEmail}: {subject}");
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"Email attempt {attempt + 1} failed for {toEmail}: {ex.Message}");
                if (attempt < retries) Thread.Sleep(1000 * (attempt + 1));
            }
        }
        LoggerService.Error($"All email attempts failed for {toEmail}");
        return false;
    }

    public bool SendRegistrationConfirmation(string toEmail, string username)
    {
        var subject = "Welcome to TradingPlatform!";
        var body = $"""
            <p>Hi {Esc(username)},</p>
            <p>Your account has been created successfully. You can now log in and start trading stocks, crypto, bonds, and commodities.</p>
            {Button("Open TradingPlatform")}
            """;
        var text = $"Hello {username},\n\nYour account has been successfully created.\n\nYou can now log in and start trading.\n\nBest regards,\nTradingPlatform Team";
        return SendEmail(toEmail, username, subject, Wrap("Your account is ready", "Welcome aboard", body), text);
    }

    public bool SendOtp(string toEmail, string username, string otp)
    {
        var subject = "Your 2FA Login Code";
        var body = $"""
            <p>Hi {Esc(username)},</p>
            <p>Use the following one-time code to finish logging in:</p>
            {CodeBox(otp)}
            <p class="meta">This code expires in <strong>5 minutes</strong>. If you didn't request it, you can safely ignore this email.</p>
            """;
        var text = $"Hello {username},\n\nYour one-time login code is:\n\n    {otp}\n\nThis code expires in 5 minutes.\n\nIf you did not request this, please ignore this email.";
        return SendEmail(toEmail, username, subject, Wrap("Your login code is inside", "Your login code", body), text);
    }

    public bool SendTradeReceipt(string toEmail, string username, Trade trade)
    {
        var subject = "Trade Executed Successfully";
        var isBuy = trade.TradeType == TradeType.Buy;
        var body = $"""
            <p>Hi {Esc(username)},</p>
            <p>Your trade was executed successfully.</p>
            {ReceiptTable(trade)}
            <p class="meta">Thank you for trading with TradingPlatform.</p>
            """;
        var text = $"Hello {username},\n\nYour trade has been executed:\n\n" +
                   $"  Type:   {trade.TradeType}\n" +
                   $"  Asset:  {trade.AssetSymbol} - {trade.AssetName}\n" +
                   $"  Qty:    {trade.Quantity}\n" +
                   $"  Price:  ${trade.PricePerUnit:F2}\n" +
                   $"  Total:  ${trade.TotalAmount:F2}\n" +
                   $"  Fee:    ${trade.Fee:F2}\n" +
                   $"  Net:    ${trade.NetAmount:F2}\n" +
                   $"  Time:   {trade.ExecutedAt:yyyy-MM-dd HH:mm:ss}\n\nThank you for trading with us.";
        return SendEmail(toEmail, username, subject, Wrap("Your trade confirmation", isBuy ? "Purchase confirmed" : "Sale confirmed", body, TealAccent), text);
    }

    public bool SendPasswordReset(string toEmail, string username, string resetCode)
    {
        var subject = "Password Reset Code";
        var body = $"""
            <p>Hi {Esc(username)},</p>
            <p>Use the following code to reset your password:</p>
            {CodeBox(resetCode)}
            <p class="meta">This code expires in <strong>10 minutes</strong>.</p>
            """;
        var text = $"Hello {username},\n\nYour password reset code is:\n\n    {resetCode}\n\nThis code expires in 10 minutes.";
        return SendEmail(toEmail, username, subject, Wrap("Reset your password", "Password reset", body), text);
    }

    public bool SendStopLossAlert(string toEmail, string username, string assetSymbol, decimal triggerPrice)
    {
        var subject = $"Stop-Loss Triggered: {assetSymbol}";
        var body = $"""
            <p>Hi {Esc(username)},</p>
            <div class="alert">
              <strong>{Esc(assetSymbol)}</strong> stop-loss triggered at <strong>${triggerPrice:F2}</strong>
            </div>
            <p>Your position has been automatically closed to protect your capital.</p>
            """;
        var text = $"Hello {username},\n\nYour stop-loss order for {assetSymbol} was triggered at ${triggerPrice:F2}.\nYour position has been automatically closed to protect your capital.";
        return SendEmail(toEmail, username, subject, Wrap($"{assetSymbol} stop-loss triggered", "Stop-loss triggered", body, AmberAccent), text);
    }

    private static string CodeBox(string code) => $"""
        <div style="background:{TealBg};border:1px solid {TealBorder};border-radius:8px;padding:20px;text-align:center;margin:20px 0;">
          <span style="font-family:'Cascadia Code',Consolas,ui-monospace,monospace;font-size:30px;font-weight:700;letter-spacing:8px;color:{TealAccent};">{Esc(code)}</span>
        </div>
        """;

    private static string Button(string label) => $"""
        <table role="presentation" cellpadding="0" cellspacing="0" style="margin:20px 0;">
          <tr><td style="background:{TealAccent};border-radius:6px;">
            <span style="display:inline-block;padding:12px 24px;color:#FFFFFF;font-weight:600;font-size:14px;">{Esc(label)}</span>
          </td></tr>
        </table>
        """;

    private static string ReceiptTable(Trade trade)
    {
        (string label, string value)[] rows =
        [
            ("Type",  trade.TradeType.ToString()),
            ("Asset", $"{trade.AssetSymbol} — {trade.AssetName}"),
            ("Quantity", trade.Quantity.ToString("F4")),
            ("Price per unit", $"${trade.PricePerUnit:F2}"),
            ("Total", $"${trade.TotalAmount:F2}"),
            ("Fee", $"${trade.Fee:F2}"),
            ("Net amount", $"${trade.NetAmount:F2}"),
            ("Executed at", trade.ExecutedAt.ToString("yyyy-MM-dd HH:mm:ss"))
        ];

        var rowsHtml = string.Join("", rows.Select((r, i) =>
        {
            var bg = i % 2 == 0 ? "#FFFFFF" : "#FAFBFC";
            var emphasize = r.label is "Net amount";
            var valueStyle = emphasize
                ? $"font-weight:700;color:{TealAccent};"
                : $"font-weight:600;color:{TextPrimary};";
            return $"""
                <tr style="background:{bg};">
                  <td style="padding:10px 16px;font-size:13px;color:{TextSecondary};border-bottom:1px solid {CardBorder};">{Esc(r.label)}</td>
                  <td style="padding:10px 16px;font-size:13px;text-align:right;{valueStyle}border-bottom:1px solid {CardBorder};">{Esc(r.value)}</td>
                </tr>
                """;
        }));

        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border:1px solid {CardBorder};border-radius:8px;overflow:hidden;margin:16px 0;">
              {rowsHtml}
            </table>
            """;
    }

    private static string Wrap(string preheader, string headline, string bodyHtml, string accent = TealAccent) => $"""
        <!doctype html>
        <html>
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
        <body style="margin:0;padding:0;background:{BodyBg};font-family:{FontStack};">
          <span style="display:none;max-height:0;overflow:hidden;">{Esc(preheader)}</span>
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{BodyBg};padding:32px 16px;">
            <tr><td align="center">
              <table role="presentation" width="480" cellpadding="0" cellspacing="0" style="background:#FFFFFF;border-radius:10px;overflow:hidden;border:1px solid {CardBorder};">
                <tr><td style="background:{NavyDark};padding:22px 32px;">
                  <span style="color:#FFFFFF;font-size:17px;font-weight:700;letter-spacing:0.4px;">TradingPlatform</span>
                </td></tr>
                <tr><td style="padding:32px;">
                  <h1 style="margin:0 0 16px;font-size:21px;color:{accent};font-family:{FontStack};">{Esc(headline)}</h1>
                  <div style="font-size:15px;line-height:1.6;color:{TextPrimary};">
                    {bodyHtml}
                  </div>
                </td></tr>
                <tr><td style="background:#FAFBFC;padding:16px 32px;border-top:1px solid {CardBorder};">
                  <span style="font-size:12px;color:{TextSecondary};">This is an automated message from TradingPlatform. If you didn't expect it, you can ignore this email.</span>
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """
        .Replace("<p>", $"<p style=\"margin:0 0 14px;\">")
        .Replace("class=\"meta\"", $"style=\"margin:14px 0 0;font-size:13px;color:{TextSecondary};\"")
        .Replace("class=\"alert\"", $"style=\"background:{AmberBg};border:1px solid {AmberBorder};border-radius:8px;padding:16px;margin:16px 0;color:{AmberAccent};font-size:15px;\"");

    private static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s);

    private MimeMessage BuildMessage(string toEmail, string toName, string subject, string htmlBody, string textBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _fromAddress));
        message.To.Add(new MailboxAddress(toName, toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody, TextBody = textBody }.ToMessageBody();
        return message;
    }
}
