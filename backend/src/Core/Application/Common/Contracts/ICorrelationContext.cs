namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// يعرّض معرّف الارتباط (CorrelationId) الخاص بالطلب الحالي
    /// حتى يمكن استخدامه في التسجيل واستجابات الأخطاء.
    /// </summary>
    public interface ICorrelationContext
    {
        string CorrelationId { get; }
    }
}
