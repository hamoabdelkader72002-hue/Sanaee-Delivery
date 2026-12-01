namespace Core.Application.Common.Context
{
    /// <summary>
    /// Context قابل للتعديل من طبقة العرض، ويُقرأ من طبقة التطبيق
    /// دون أن تعتمد طبقة التطبيق على ASP.NET Core.
    /// </summary>
    public sealed class CorrelationContext : Core.Application.Common.Contracts.ICorrelationContext
    {
        public string CorrelationId { get; set; } = string.Empty;
    }
}
