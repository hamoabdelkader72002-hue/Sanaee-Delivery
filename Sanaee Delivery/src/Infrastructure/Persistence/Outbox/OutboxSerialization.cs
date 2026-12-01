using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Persistence.Outbox
{
    public static class OutboxSerialization
    {
        /// <summary>
        /// إعدادات موحدة بين الكتابة والقراءة.
        /// IgnoreCycles يمنع تعليق التسلسل إذا احتوى حدث قديم على كيان له علاقات دائرية.
        /// </summary>
        public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }
}
