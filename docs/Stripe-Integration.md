# تكامل Stripe في Sanaee Delivery

هذا الملف يشرح تكامل Stripe الموجود في الـ Backend، ولماذا تم تصميمه بهذا الشكل، وكيف يمكن اختباره محليًا.

---

## 1. الفكرة الأساسية

الدفع بالبطاقة لا يصبح ناجحًا داخل النظام بمجرد أن يقول العميل إنه دفع.

الترتيب الصحيح:

1. الـ Backend ينشئ **PaymentIntent** لدى Stripe.
2. الـ Backend يرجّع **clientSecret** للواجهة.
3. الواجهة تؤكد البطاقة باستخدام **Stripe.js**.
4. Stripe يرسل **Webhook** موقّعًا إلى الـ API.
5. الـ API يتحقق من التوقيع، ثم يغيّر حالة الدفعة الداخلية.

> القاعدة: **Stripe Webhook هو مصدر الحقيقة**، وليس استدعاء العميل ولا حالة الواجهة.

---

## 2. لماذا PaymentIntent وليس Checkout؟

استخدمنا **PaymentIntent** لأن:

- الواجهة تريد التحكم في شكل صفحة الدفع.
- الـ Backend يريد إنشاء الدفعة الداخلية أولًا.
- يمكن إعادة استخدام نفس الـ PaymentIntent عند إعادة المحاولة.
- يناسب تطبيقًا فيه محفظة وطلبات ودفع بطاقة.

لو استخدمنا **Checkout Session** لكان Stripe سيفتح صفحة دفع مستضافة بالكامل، وهذا يغيّر تجربة المستخدم وقد لا يناسب شكل التطبيق الحالي.

---

## 3. المسار الكامل

```text
العميل / الواجهة
      |
      | 1) POST /api/Payments
      v
إنشاء Payment بحالة Pending
      |
      | 2) POST /api/Payments/{paymentId}/stripe/intent?userId=...
      v
Stripe PaymentIntent
      |
      | 3) يرجع clientSecret للواجهة
      v
Stripe.js يؤكد البطاقة
      |
      | 4) Stripe -> POST /api/Payments/webhook/stripe
      v
التحقق من التوقيع ثم:
  payment_intent.succeeded  -> Success
  payment_intent.canceled   -> Failed
  charge.refunded           -> Refunded
```

---

## 4. المسارات الجديدة

### أ) إنشاء PaymentIntent

```http
POST /api/Payments/{paymentId}/stripe/intent?userId={userId}
```

مثال الاستجابة:

```json
{
  "paymentId": 1011,
  "paymentIntentId": "pi_3...",
  "clientSecret": "pi_3..._secret_...",
  "publishableKey": "pk_test_...",
  "amount": 10.00,
  "currency": "egp"
}
```

الواجهة تستخدم `clientSecret` مع Stripe.js، ويمكنها استخدام `publishableKey` لتهيئة Stripe.

### ب) Webhook

```http
POST /api/Payments/webhook/stripe
Header: Stripe-Signature: t=...,v1=...
Body: JSON الخام من Stripe
```

**مهم:** يجب قراءة الجسم الخام كما هو. أي إعادة تسلسل JSON قبل التحقق من التوقيع ستجعل التوقيع غير صالح.

---

## 5. الملفات والمسؤوليات

| الملف | المسؤولية |
|---|---|
| `Core/Application/Common/Payments/IExternalPaymentGateway.cs` | واجهة مستقلة عن Stripe |
| `Infrastructure/Persistence/Payments/StripePaymentGateway.cs` | التنفيذ الفعلي لـ Stripe |
| `Infrastructure/Persistence/Payments/StripeOptions.cs` | إعدادات Stripe |
| `CreateStripePaymentIntentCommandHandler.cs` | إنشاء أو إرجاع PaymentIntent |
| `HandleExternalPaymentWebhookCommandHandler.cs` | معالجة أحداث Stripe |
| `PaymentsController.cs` | نقاط النهاية |
| `OrderRefundService.cs` | الاسترداد الخارجي ثم عكس التسوية |
| `Payment.cs` | حالة الدفعة ومراجع Stripe |
| `PaymentConfiguration.cs` | أعمدة وفهرس `ExternalPaymentId` |

---

## 6. قاعدة البيانات

تمت إضافة:

- `Payments.ExternalPaymentId` — معرّف PaymentIntent لدى Stripe.
- `Payments.ExternalRefundId` — معرّف عملية الاسترداد لدى Stripe.
- فهرس فريد مفلتر:

```text
UX_Payments_ExternalPaymentId
```

الغرض: منع ربط نفس PaymentIntent بأكثر من دفعة داخلية.

الـ migration المطبقة:

```text
20261102173623_AddStripePaymentReferences
```

---

## 7. تحويل المبلغ

Stripe لا يستخدم الجنيه مباشرة، بل **أصغر وحدة نقدية**.

للجنيه المصري:

```text
10.00 EGP -> 1000 piasters
```

لذلك:

```text
StripeAmount = InternalAmount * AmountMultiplier
```

الإعداد الافتراضي:

```json
"AmountMultiplier": 100
```

---

## 8. الإعدادات

القسم في `appsettings.json`:

```json
"Stripe": {
  "SecretKey": "",
  "PublishableKey": "",
  "WebhookSecret": "",
  "Currency": "egp",
  "AmountMultiplier": 100
}
```

- `SecretKey` و`WebhookSecret` **لا** يجب رفعهما إلى Git.
- الأفضل استخدام متغيرات بيئة أو User Secrets.
- `PublishableKey` يمكن إرساله للواجهة.

### تشغيل محلي باستخدام متغيرات البيئة

PowerShell:

```powershell
$env:Stripe__SecretKey = "sk_test_..."
$env:Stripe__PublishableKey = "pk_test_..."
$env:Stripe__WebhookSecret = "whsec_..."
dotnet run --project "src\Presentation\API\API.csproj" --urls "http://localhost:5270"
```

---

## 9. أحداث Stripe المعالجة

| الحدث | السلوك |
|---|---|
| `payment_intent.succeeded` | تحويل الدفعة إلى `Success` وتشغيل شحن المحفظة أو تسوية الطلب |
| `payment_intent.canceled` | تحويل الدفعة إلى `Failed` |
| `payment_intent.payment_failed` | **يُتجاهل عن قصد** |
| `charge.refunded` | استرداد كامل لدفعة طلب بطاقة وتحويلها إلى `Refunded` |
| أي حدث آخر | يُتجاهل ويُرجع `200` حتى لا يعيد Stripe إرساله بلا نهاية |

### لماذا نتجاهل `payment_intent.payment_failed`؟

لأن فشل محاولة بطاقة لا يعني بالضرورة أن الـ PaymentIntent نفسه انتهى. يمكن للعميل إعادة المحاولة بنفس الـ PaymentIntent.

لو حوّلنا الدفعة إلى `Failed` عند أول محاولة فاشلة، قد نرفض نجاحًا لاحقًا لنفس العملية.

لذلك:

- `payment_intent.canceled` = إلغاء نهائي -> `Failed`.
- `payment_intent.payment_failed` = محاولة فاشلة قابلة لإعادة المحاولة -> لا تغيير.

---

## 10. معالجة التكرار

Stripe قد يعيد إرسال نفس الحدث أكثر من مرة.

الكود يتعامل مع ذلك:

- `succeeded` على دفعة `Success` أو `Refunded` -> لا شيء.
- `canceled` على دفعة غير `Pending` -> لا شيء.
- `charge.refunded` على دفعة غير `Success` -> لا شيء.
- `MarkPaymentAsSuccessCommandHandler` نفسه لا يضيف رصيدًا مرتين.
- `RowVersion` يمنع تعارض عمليتين في نفس اللحظة.

---

## 11. الاسترداد

### أ) استرداد يدوي من لوحة الإدارة

`POST /api/Payments/refund`

الترتيب:

1. التحقق أن الدفعة `Success` وأنها دفعة طلب.
2. إذا كانت بطاقة: استدعاء Stripe Refund أولًا.
3. بعد نجاح Stripe: عكس تسوية المزوّد.
4. تحويل الدفعة إلى `Refunded`.

### ب) استرداد خارجي من لوحة Stripe

Stripe يرسل `charge.refunded`:

1. البحث عن الدفعة بواسطة `ExternalPaymentId`.
2. التأكد أن الاسترداد كامل.
3. عكس التسوية.
4. تحويل الدفعة إلى `Refunded`.

### لماذا Stripe أولًا ثم قاعدة البيانات؟

لو تم عكس التسوية أولًا ثم فشل استرداد Stripe، ستكون البيانات المالية غير متسقة.

لو نجح استرداد Stripe ثم فشل تحديث قاعدة البيانات، فإن Webhook اللاحق يعيد المطابقة ويصحح الحالة.

---

## 12. Idempotency

### داخل النظام

`Payments.IdempotencyKey` يمنع إنشاء نفس الدفعة مرتين عند إعادة إرسال الطلب.

### عند Stripe

```text
payment-intent-{paymentId}
refund-{paymentIntentId}
```

هذه المفاتيح تمنع Stripe من إنشاء PaymentIntent جديد أو Refund جديد عند إعادة المحاولة بسبب Timeout.

> ملاحظة: مفتاح Idempotency الداخلي ومفتاح Stripe مفهومان متشابهان لكنهما منفصلان.

---

## 13. الاختبار المحلي

### 1) تثبيت Stripe CLI

```powershell
stripe login
```

### 2) تشغيل الاستماع للـ Webhook

```powershell
stripe listen --forward-to http://localhost:5270/api/Payments/webhook/stripe
```

Stripe CLI سيطبع `whsec_...`، ضعه في `Stripe:WebhookSecret`.

### 3) تشغيل الـ API

```powershell
dotnet run --project "src\Presentation\API\API.csproj" --urls "http://localhost:5270"
```

### 4) إنشاء دفعة

```http
POST /api/Payments
Content-Type: application/json
Idempotency-Key: stripe-test-001

{
  "amount": 10,
  "method": 2,
  "type": 2,
  "userId": 2,
  "orderId": null
}
```

`method = 2` تعني `CreditCard`، و`type = 2` تعني `WalletTopUp`.

### 5) إنشاء PaymentIntent

```http
POST /api/Payments/{paymentId}/stripe/intent?userId=2
```

### 6) الدفع ببطاقة اختبار

استخدم Stripe.js في الواجهة، أو Stripe CLI لتأكيد الـ PaymentIntent في بيئة الاختبار.

بطاقات اختبار شائعة:

```text
4242 4242 4242 4242  -> نجاح
4000 0025 0000 3155  -> يتطلب 3D Secure
4000 0000 0000 9995  -> فشل
```

---

## 14. نصائح تعليمية

### ما الفرق بين `SecretKey` و`PublishableKey`؟

- `PublishableKey`: عام، يستخدم في الواجهة.
- `SecretKey`: سري، يستخدم في الـ Backend فقط.

### ما الفرق بين `clientSecret` و`PaymentIntentId`؟

- `PaymentIntentId`: معرّف العملية.
- `clientSecret`: مفتاح تستخدمه الواجهة لتأكيد العملية. لا يعطي صلاحية على حساب Stripe كله.

### لماذا لا نثق بالعميل؟

لأن أي شخص يستطيع إرسال طلب مزيف يقول فيه "الدفع نجح". التوقيع من Stripe هو الدليل.

---

## 15. القيود الحالية

- Stripe يدعم حاليًا **البطاقات فقط**.
- `Fawry` و`VodafoneCash` ما زالا يدويين/معلّقين.
- الاسترداد الجزئي غير مدعوم.
- استرداد شحن المحفظة من لوحة Stripe غير مربوط بعكس رصيد المحفظة.
- الدفعات القديمة التي لا تملك `ExternalPaymentId` لا يمكن استردادها تلقائيًا من Stripe.
- اختبار Webhook تم محليًا بتوقيع صناعي، واختبار PaymentIntent الحقيقي يحتاج مفاتيح Stripe Test.

---

## 16. الاختبارات الآلية

تمت إضافة مشروع:

```text
tests/Sanaee.Delivery.UnitTests
```

ويغطي:

- إنشاء توقيع Stripe صالح والتحقق منه.
- رفض التوقيع غير الصالح.
- رفض الطلب عند غياب `WebhookSecret`.
- تحويل `payment_intent.succeeded` إلى حدث نجاح.
- تحويل `payment_intent.canceled` إلى حدث فشل.
- تحويل `charge.refunded` إلى حدث استرداد.
- تجاهل العملة غير المتوقعة.
- تجاهل الأحداث غير المعروفة.
- التأكد من أن الدفعة الناجحة لا تُؤكد مرتين.
- التأكد من أن المبلغ المختلف لا يؤكد الدفعة.
- التأكد من أن `ExternalPaymentId` المختلف لا يطابق دفعة أخرى.
- قواعد حالة `Payment` مثل الربط والاسترداد.
- اختبارات تكامل على قاعدة SQLite داخلية تؤكد أن شحن المحفظة لا يحدث قبل تأكيد الدفع، ويحدث مرة واحدة فقط.
- اختبار عكس تسوية المزوّد عند استرداد دفعة طلب، ومنع استدعاء Stripe أو خصم المبلغ مرتين عند تكرار الاسترداد.

اختبارات التكامل تستخدم SQLite داخل الذاكرة وبوابة دفع وهمية، لذلك لا تحتاج SQL Server ولا مفاتيح Stripe.

تشغيل الاختبارات:

```powershell
dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"
```

هذه الاختبارات لا تتصل بـ Stripe ولا تحتاج أي مفاتيح حقيقية.

---

## 17. استكشاف الأخطاء

### `Stripe غير مهيأ`

`Stripe:SecretKey` فارغ. أضف مفتاح Test.

### `توقيع Stripe غير صالح`

- تأكد أن `WebhookSecret` هو سر الـ Webhook الصحيح.
- تأكد أن الـ body يُقرأ خامًا.
- لا تعد تسلسل JSON قبل التحقق.

### Webhook يعيد 200 لكن الدفعة لا تتغير

- ربما الحدث لا يخص دفعة موجودة.
- ربما المبلغ مختلف عن مبلغ الدفعة.
- ربما الحدث مكرر.
- راجع `ExternalPaymentId` في جدول `Payments`.

### الدفع ناجح في Stripe لكن الدفعة Pending

- الـ Webhook لم يصل.
- أو التوقيع فشل.
- أو `ExternalPaymentId` غير مرتبط بالدفعة.
- راجع سجلات الـ API وStripe CLI.
