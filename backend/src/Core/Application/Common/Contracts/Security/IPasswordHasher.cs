namespace Core.Application.Common.Contracts.Security
{
    public interface IPasswordHasher
    {
        public string Hash(string inputPassword);
        public bool Verify(string inputPassword, string hashedPassword);
        public void VerifyDummy(string inputPassword);

        /// <summary>
        /// true إذا كانت التجزئة المخزَّنة بصيغة قديمة/بعدد تكرارات أقل من المطلوب،
        /// فيُعاد تجزئتها بعد نجاح تسجيل الدخول (rehash-on-login).
        /// </summary>
        public bool NeedsRehash(string hashedPassword);
    }
}
