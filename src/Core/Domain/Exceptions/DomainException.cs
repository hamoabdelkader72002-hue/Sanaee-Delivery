namespace Core.Domain.Exceptions
{
    public class DomainException : Exception
    {
        /// <summary>
        /// كود ثابت يمكن للعميل الاعتماد عليه بدل مطابقة نص الرسالة.
        /// </summary>
        public string Code { get; }

        public DomainException(string message, string code = "DOMAIN_ERROR")
            : base(message)
        {
            Code = code;
        }
    }
}
