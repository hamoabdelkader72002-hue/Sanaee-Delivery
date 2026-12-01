# OTP وتفعيل الحساب والمحفظة

هذا الملف يوضح التعديلات الخاصة بإرسال رمز التحقق OTP، وتفعيل الحساب الجديد، وإنشاء المحفظة، ومعالجة المستخدمين القدامى الذين لا يملكون محفظة.

---

## 1. إرسال OTP

### المسار

```http
POST /api/UserPhones/send-otp
Content-Type: application/json
```

### الطلب

```json
{
  "phoneNumber": "+201234567890",
  "purpose": "Registration"
}
```

`purpose` اختياري، وقيمته الافتراضية `Registration` للحفاظ على توافق العملاء الحاليين.

القيم المتاحة:

| القيمة | الاستخدام |
|---|---|
| `Registration` | إنشاء حساب عميل أو مزوّد جديد |
| `PhoneVerification` | إضافة أو تغيير رقم هاتف لحساب موجود |

### ماذا يحدث داخليًا؟

1. يتم إنشاء رمز من 6 أرقام باستخدام `RandomNumberGenerator`.
2. يتم إرسال SMS فعليًا عبر مزوّد الإعدادات.
3. يتم عمل حتى 3 محاولات إرسال عند فشل الشبكة أو رد المزوّد.
4. لا يتم حفظ الرمز في الذاكرة إلا بعد نجاح الإرسال.
5. عند فشل الإرسال بعد كل المحاولات يتم إرجاع `503 Service Unavailable`، ولا يتم إرجاع نجاح وهمي.
6. الرمز صالح 10 دقائق، وبحد أقصى 5 محاولات تحقق خاطئة.
7. الرمز مرتبط بالهاتف والغرض، فلا يصلح لرقم آخر أو غرض آخر.

---

## 2. إعداد مزوّد SMS

القسم المستخدم هو `Notifications` الموجود في `appsettings.json`.

### خيار Twilio

```json
{
  "Notifications": {
    "Provider": "twilio",
    "Otp": {
      "AllowLoggingFallback": false
    },
    "Twilio": {
      "AccountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "AuthToken": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "FromNumber": "+1234567890"
    }
  }
}
```

### خيار Webhook

```json
{
  "Notifications": {
    "Provider": "webhook",
    "Otp": {
      "AllowLoggingFallback": false
    },
    "Webhook": {
      "Url": "https://sms-provider.example.com/send",
      "ApiKey": "your-api-key"
    }
  }
}
```

يرسل الـ Webhook جسمًا بهذا الشكل:

```json
{
  "channel": "sms",
  "to": "+201234567890",
  "title": "رمز تحقق",
  "message": "رمز التحقق الخاص بك...",
  "sentAt": "2026-11-03T10:00:00Z"
}
```

### وضع التطوير فقط

لا يوجد إرسال SMS حقيقي بشكل افتراضي. في `appsettings.Development.json` تم تفعيل:

```json
{
  "Notifications": {
    "Otp": {
      "AllowLoggingFallback": true
    }
  }
}
```

في هذه الحالة فقط يتم طباعة رمز OTP في الـ logs مع تحذير واضح. هذا الوضع غير مفعّل في `appsettings.json` الأساسي.

> في الإنتاج يجب ضبط مزوّد SMS حقيقي، وإبقاء `AllowLoggingFallback` بقيمة `false`.

---

## 3. إنشاء الحساب والمحفظة

عند إنشاء عميل أو مزوّد:

1. يتم التحقق من OTP أولًا.
2. يتم إنشاء `User` مع `IsActive = true`، لأن الهاتف تم التحقق منه بالفعل.
3. يتم إنشاء `Wallet` مرتبطة بالمستخدم في نفس المعاملة.
4. لا يتم استهلاك رمز OTP إلا بعد نجاح حفظ المستخدم والمحفظة.
5. لو فشل الحفظ أو المعاملة، يبقى الرمز صالحًا ولا يُنشأ حساب ناقص.

المسارات المتأثرة:

- `POST /api/Customers`
- `POST /api/Providers`

---

## 4. Backfill للمستخدمين القدامى

تمت إضافة Migration:

```text
src/Infrastructure/Persistence/Migrations/20261103095844_BackfillMissingWallets.cs
```

تقوم بإنشاء محفظة برصيد صفر لكل مستخدم موجود لا يملك محفظة:

```sql
INSERT INTO [Wallets] ([Balance], [CreatedAt], [IsActive], [UserId])
SELECT 0, SYSUTCDATETIME(), 1, u.[UserId]
FROM [Users] AS u
WHERE NOT EXISTS (
    SELECT 1
    FROM [Wallets] AS w
    WHERE w.[UserId] = u.[UserId]
);
```

ملاحظات:

- لا تلمس المحافظ الموجودة.
- لا تفعّل الحسابات المجمّدة أو الموقوفة تلقائيًا.
- تم تطبيقها على قاعدة البيانات المحلية، وأصبح عدد المستخدمين مساويًا لعدد المحافظ.

---

## 5. الاختبارات

تمت إضافة اختبارات تغطي:

- فشل إرسال SMS لا يخزّن رمزًا صالحًا.
- نجاح الإرسال يسمح بإنشاء عميل.
- العميل الجديد يكون `IsActive = true` ويملك محفظة.
- المزوّد الجديد يكون `IsActive = true` ويملك محفظة.
- الرمز لا يصلح لغرض أو رقم مختلف.

تشغيل الاختبارات:

```powershell
dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"
```

---

## 6. قيود معروفة

- رموز OTP محفوظة في `IMemoryCache`، لذلك هي مناسبة لخادم واحد. عند تشغيل أكثر من نسخة من الـ API يجب استخدام Cache موزّع مثل Redis.
- المستخدمون القدامى غير المفعّلين لا يتم تفعيلهم تلقائيًا في الـ Backfill، لأن التفعيل الجماعي قد يفتح حسابات موقوفة. يمكن تفعيلهم يدويًا من لوحة الإدارة بعد المراجعة.
