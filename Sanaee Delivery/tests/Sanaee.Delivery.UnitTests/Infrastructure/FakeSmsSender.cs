using System.Text.RegularExpressions;
using Core.Application.Common.Contracts;
using Core.Application.Common.Models;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// مزوّد SMS وهمي يسجّل الرسالة ويستخرج رمز OTP منها للاختبار.
/// </summary>
internal sealed class FakeSmsSender : ISmsSender
{
    public bool Success { get; set; } = true;
    public int CallCount { get; private set; }
    public string? LastPhoneNumber { get; private set; }
    public string? LastMessage { get; private set; }

    public Task<SmsSendResult> SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cts)
    {
        CallCount++;
        LastPhoneNumber = phoneNumber;
        LastMessage = message;

        return Task.FromResult(
            Success
                ? new SmsSendResult(true)
                : new SmsSendResult(false, "فشل وهمي في الاختبار."));
    }

    public string ExtractCode()
    {
        if (string.IsNullOrWhiteSpace(LastMessage))
            throw new InvalidOperationException("لم تُرسل أي رسالة SMS بعد.");

        var match = Regex.Match(LastMessage, @"\b\d{6}\b");
        if (!match.Success)
            throw new InvalidOperationException("لم يتم العثور على رمز OTP في الرسالة.");

        return match.Value;
    }
}
