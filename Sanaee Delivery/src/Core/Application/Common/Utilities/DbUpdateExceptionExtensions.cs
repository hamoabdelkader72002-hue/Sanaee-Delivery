using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Utilities
{
    /// <summary>
    /// تمييز أخطاء القيد الفريد عن باقي أخطاء قاعدة البيانات حتى نعيد 409
    /// بدل تحويل التعارض المتزامن إلى 500.
    /// </summary>
    public static class DbUpdateExceptionExtensions
    {
        public static bool IsUniqueConstraintViolation(this DbUpdateException exception)
        {
            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                var message = current.Message;

                if (message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("duplicate entry", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("Cannot insert duplicate key", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var numberProperty = current.GetType().GetProperty("Number");
                if (numberProperty?.GetValue(current) is int number &&
                    number is 2601 or 2627)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
