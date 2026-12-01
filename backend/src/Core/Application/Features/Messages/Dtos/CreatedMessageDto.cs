namespace Core.Application.Features.Messages.Dtos
{
    /// <summary>
    /// نتيجة إنشاء رسالة: رقم قاعدة البيانات والمفتاح الثابت الذي
    /// يمكن للعميل استخدامه قبل وصول البث اللحظي.
    /// </summary>
    public sealed record CreatedMessageDto(int Id, Guid MessageKey);
}
