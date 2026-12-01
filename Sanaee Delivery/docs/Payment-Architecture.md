# معمارية عملية الدفع في Sanaee Delivery

هذا المستند يشرح معمارية الدفع كما هي منفّذة فعليًا في الـ Backend، وليس تصورًا نظريًا.  
الفكرة الأساسية:

> **العميل لا يملك صلاحية تأكيد الدفع. Stripe Webhook هو مصدر الحقيقة للبطاقة، والمحفظة والتحصيل النقدي لهما مسارات داخلية مستقلة.**

---

## 1. المخطط العام للمكوّنات

```mermaid
flowchart TB
    subgraph Client["العميل / التطبيق"]
        UI["واجهة المستخدم"]
        STRIPEJS["Stripe.js<br/>تأكيد البطاقة"]
    end

    subgraph Presentation["Presentation / API"]
        CONTROLLER["PaymentsController"]
        WEBHOOK["POST /api/Payments/webhook/stripe"]
    end

    subgraph Application["Application / Core"]
        CREATE["CreatePayment<br/>CommandHandler"]
        INTENT["CreateStripePaymentIntent<br/>CommandHandler"]
        SUCCESS["MarkPaymentAsSuccess<br/>CommandHandler"]
        FAILED["MarkPaymentAsFailed<br/>CommandHandler"]
        REFUNDCMD["RefundPayment<br/>CommandHandler"]
        WEBHOOKHANDLER["HandleExternalPaymentWebhook<br/>CommandHandler"]
        REFUNDSERVICE["OrderRefundService"]
        SETTLEMENT["OrderSettlementService"]
        GATEWAYPORT["IExternalPaymentGateway<br/>Port"]
    end

    subgraph Domain["Domain"]
        PAYMENT["Payment"]
        WALLET["Wallet / WalletTransaction"]
        ORDER["Order / Offer / Provider"]
    end

    subgraph Infrastructure["Infrastructure"]
        REPOS["EF Core<br/>Repositories / UnitOfWork"]
        STRIPEGW["StripePaymentGateway<br/>Adapter"]
        OPTIONS["StripeOptions"]
        DB[("SQL Server")]
    end

    subgraph External["External"]
        STRIPEAPI["Stripe API"]
        STRIPEWEBHOOK["Stripe Webhooks"]
    end

    UI -->|"POST /api/Payments"| CONTROLLER
    CONTROLLER --> CREATE
    UI -->|"POST /{paymentId}/stripe/intent"| CONTROLLER
    CONTROLLER --> INTENT
    INTENT --> GATEWAYPORT
    GATEWAYPORT -.-> STRIPEGW
    STRIPEGW --> OPTIONS
    STRIPEGW --> STRIPEAPI
    INTENT -->|"clientSecret + publishableKey"| UI
    UI --> STRIPEJS
    STRIPEJS --> STRIPEAPI

    STRIPEAPI --> STRIPEWEBHOOK
    STRIPEWEBHOOK --> WEBHOOK
    WEBHOOK --> STRIPEGW
    WEBHOOK --> WEBHOOKHANDLER
    WEBHOOKHANDLER --> SUCCESS
    WEBHOOKHANDLER --> FAILED
    WEBHOOKHANDLER --> REFUNDSERVICE

    CREATE --> PAYMENT
    CREATE --> WALLET
    CREATE --> ORDER
    SUCCESS --> PAYMENT
    SUCCESS --> WALLET
    SUCCESS --> SETTLEMENT
    SETTLEMENT --> WALLET
    SETTLEMENT --> ORDER
    FAILED --> PAYMENT
    REFUNDCMD --> REFUNDSERVICE
    REFUNDSERVICE --> SETTLEMENT
    REFUNDSERVICE --> WALLET
    REFUNDSERVICE --> GATEWAYPORT
    REFUNDSERVICE --> PAYMENT

    PAYMENT --> REPOS
    WALLET --> REPOS
    ORDER --> REPOS
    REPOS --> DB
```

### قراءة المخطط

- **API Layer**: يستقبل الطلبات ويعيد النتائج، ولا يحتوي قواعد العمل.
- **Application Layer**: يحتوي Handlers وقواعد التنسيق والتحقق والتسوية.
- **Domain Layer**: يحتوي `Payment` و`Wallet` و`Order` وقواعد الحالة والانتقالات.
- **Infrastructure Layer**: تنفيذ EF Core وStripe خلف واجهة `IExternalPaymentGateway`.
- **Stripe**: بوابة خارجية للبطاقات فقط، وتُبلّغ النظام عبر Webhook موقّع.

---

## 2. مخطط تسلسل دفع الطلب بالبطاقة

```mermaid
sequenceDiagram
    autonumber
    actor C as العميل
    participant UI as الواجهة
    participant API as PaymentsController
    participant APP as Application Handlers
    participant DB as SQL Server
    participant GW as StripePaymentGateway
    participant ST as Stripe
    participant WH as Webhook Handler
    participant SET as OrderSettlementService

    C->>UI: اختيار الدفع بالبطاقة
    UI->>API: POST /api/Payments<br/>{ CreditCard, OrderPayment, orderId, userId }
    API->>APP: CreatePaymentCommand
    APP->>DB: التحقق من المستخدم والطلب والمبلغ
    APP->>DB: إنشاء Payment = Pending + Audit
    APP-->>UI: paymentId

    UI->>API: POST /api/Payments/{paymentId}/stripe/intent?userId=...
    API->>APP: CreateStripePaymentIntentCommand
    APP->>GW: CreatePaymentIntentAsync(...)
    GW->>ST: PaymentIntent<br/>amount + EGP + metadata
    ST-->>GW: PaymentIntentId + clientSecret
    GW-->>APP: ExternalPaymentIntent
    APP->>DB: حفظ ExternalPaymentId
    APP-->>UI: clientSecret + publishableKey

    UI->>ST: Stripe.js<br/>confirmCardPayment(clientSecret)
    ST-->>UI: نتيجة تأكيد البطاقة

    Note over ST,API: Stripe يرسل الحدث من الخادم وليس من الواجهة
    ST->>API: POST /api/Payments/webhook/stripe<br/>Stripe-Signature + raw body
    API->>GW: ParseWebhook(rawBody, signature)
    GW-->>API: ExternalPaymentWebhookEvent
    API->>WH: HandleExternalPaymentWebhookCommand
    WH->>DB: البحث عن Payment<br/>ExternalPaymentId أو metadata.paymentId

    alt payment_intent.succeeded
        WH->>APP: MarkPaymentAsSuccessCommand
        APP->>DB: Payment = Success + PaidAt
        alt WalletTopUp
            APP->>DB: إضافة الرصيد مرة واحدة<br/>+ WalletTransaction
        else OrderPayment
            APP->>SET: SettleAsync(payment)
            SET->>DB: إيداع أرباح المزوّد<br/>ثم خصم عمولة المنصة
        end
        APP->>DB: Audit PaymentConfirmed
    else payment_intent.canceled
        WH->>APP: MarkPaymentAsFailedCommand
        APP->>DB: Payment = Failed
    else charge.refunded
        WH->>APP: RefundSuccessfulPaymentAsync(...)
        APP->>DB: عكس التسوية + Payment = Refunded
    else payment_intent.payment_failed أو حدث آخر
        WH-->>ST: تجاهل مع إرجاع 200
    end

    API-->>ST: 200 OK
```

### لماذا هذا الترتيب؟

1. **الدفعة الداخلية تُنشأ أولًا** حتى يكون لدينا `paymentId` ثابت نربطه بـ Stripe.
2. **العميل يؤكد البطاقة مباشرة مع Stripe** باستخدام `clientSecret`، ولا يمر رقم البطاقة على الـ Backend.
3. **الـ Webhook هو الذي يغيّر الحالة إلى `Success`**، وليس استجابة الواجهة.
4. **التسوية المالية تحدث في نفس معاملة تأكيد الدفع**، فلا يصبح الطلب مدفوعًا دون تسوية المزوّد.

---

## 3. مخطط حالات الدفعة

```mermaid
stateDiagram-v2
    [*] --> Pending: إنشاء دفعة خارجية أو نقدية
    [*] --> Success: دفع محفظة فوري

    Pending --> Success: Webhook succeeded<br/>أو تأكيد OTP نقدي<br/>أو تأكيد إداري
    Pending --> Failed: payment_intent.canceled<br/>أو رفض/إلغاء الطلب
    Pending --> Disputed: اعتراض على التحصيل النقدي

    Disputed --> Success: موافقة الإدارة
    Disputed --> Failed: رفض الإدارة أو إلغاء الطلب

    Success --> Refunded: استرداد يدوي<br/>أو charge.refunded

    Success --> Success: حدث مكرر / no-op
    Failed --> [*]
    Refunded --> [*]
```

### ملاحظات على الحالات

- `Pending`: الدفعة موجودة لكن لم يُؤكد نجاحها بعد.
- `Success`: تم التأكيد، وتم شحن المحفظة أو تسوية الطلب حسب النوع.
- `Failed`: فشل نهائي، ولا تُعاد للحياة؛ يجب إنشاء دفعة جديدة.
- `Refunded`: تم استرداد المبلغ.
- `Disputed`: خاصة بالتحصيل النقدي قبل تأكيده.
- الدفعة المكررة أو الحدث المتأخر بعد الاسترداد لا يضيف رصيدًا جديدًا.

---

## 4. مسارات الدفع المختلفة

| النوع | الوسيلة | عند الإنشاء | مصدر التأكيد | التسوية |
|---|---|---|---|---|
| `OrderPayment` | `CreditCard` | `Pending` | Stripe Webhook `payment_intent.succeeded` | إيداع أرباح المزوّد وخصم العمولة |
| `OrderPayment` | `Cash` | `Pending` + OTP | الفني يدخل رمز العميل | إيداع أرباح المزوّد وخصم العمولة |
| `OrderPayment` | `Wallet` | خصم فوري ثم `Success` | داخلي | إيداع أرباح المزوّد وخصم العمولة |
| `WalletTopUp` | `CreditCard` | `Pending` | Stripe Webhook | إضافة الرصيد بعد التأكيد فقط |
| `WalletTopUp` | `Fawry` / `VodafoneCash` | `Pending` | تأكيد يدوي/إداري | إضافة الرصيد بعد التأكيد |
| `SubscriptionFee` | `Wallet` | خصم فوري ثم `Success` | داخلي | لا توجد تسوية طلب |
| `SubscriptionFee` | `Cash` | مرفوض | — | — |

### قاعدة مهمة

شحن المحفظة **لا يضيف الرصيد عند إنشاء الدفعة**، بل فقط داخل `MarkPaymentAsSuccessCommandHandler` بعد التأكيد.  
هذا يمنع المستخدم من شحن محفظته بمجرد إنشاء دفعة لم تدفع بعد.

---

## 5. التحصيل النقدي

```mermaid
sequenceDiagram
    autonumber
    actor C as العميل
    participant API as API
    participant APP as CreatePayment
    participant DB as DB
    actor P as الفني
    participant CONFIRM as ConfirmCashPayment

    C->>API: POST /api/Payments<br/>Cash + OrderPayment
    API->>APP: CreatePaymentCommand
    APP->>DB: Payment = Pending
    APP->>DB: إنشاء OTP صالح 24 ساعة
    APP-->>C: إشعار/دفع Push برمز التحقق

    C->>P: يعرض رمز التحقق عند إتمام العمل
    P->>API: POST /api/Payments/{id}/confirm-cash<br/>{ code }
    API->>CONFIRM: ConfirmCashPaymentCommand
    CONFIRM->>DB: التحقق من الرمز والصلاحية والمحاولات
    alt الرمز صحيح
        CONFIRM->>DB: Payment = Success
        CONFIRM->>DB: تسوية أرباح المزوّد
        CONFIRM->>DB: Audit CashCollected
    else الرمز خطأ
        CONFIRM->>DB: زيادة عدد المحاولات
    end
```

- الرمز صالح **24 ساعة**.
- الحد الأقصى **5 محاولات**.
- يمكن للعميل الاعتراض قبل التأكيد فيتحول الدفع إلى `Disputed`.
- الإدارة تستطيع اعتماد النزاع أو رفضه.

---

## 6. الاسترداد

### أ) استرداد يدوي من الإدارة

```mermaid
flowchart LR
    A["PATCH /api/Payments/refund"] --> B["RefundPaymentCommand"]
    B --> C{"Payment = Success<br/>و Type = OrderPayment؟"}
    C -- لا --> X["رفض"]
    C -- نعم --> D{"الوسيلة بطاقة؟"}
    D -- نعم --> E["Stripe Refund أولًا"]
    E --> F["عكس تسوية المزوّد"]
    D -- لا --> F
    F --> G{"الوسيلة محفظة؟"}
    G -- نعم --> H["إعادة المبلغ لمحفظة العميل"]
    G -- لا --> I["لا إعادة تلقائية للمحفظة"]
    H --> J["Payment = Refunded"]
    I --> J
    J --> K["Audit PaymentRefunded"]
```

### ب) استرداد من لوحة Stripe

Stripe يرسل `charge.refunded`:

1. البحث عن الدفعة بـ `ExternalPaymentId`.
2. التأكد أن الاسترداد كامل.
3. عكس تسوية المزوّد.
4. تحويل الدفعة إلى `Refunded`.
5. تسجيل Audit.

### لماذا Stripe أولًا؟

لو عكسنا التسوية أولًا ثم فشل استرداد Stripe، ستكون البيانات المالية غير متسقة.  
أما لو نجح Stripe ثم فشل تحديث قاعدة البيانات، فإن Webhook اللاحق يعيد المطابقة ويصحح الحالة.

### القيود الحالية

- الاسترداد الجزئي غير مدعوم؛ فقط الاسترداد الكامل.
- استرداد شحن المحفظة من لوحة Stripe غير مربوط بعكس رصيد المحفظة.
- الدفعات القديمة بدون `ExternalPaymentId` لا يمكن استردادها تلقائيًا من Stripe.

---

## 7. إلغاء الطلب

عند إلغاء الطلب، `OrderRefundService.RefundOrderPaymentsAsync` يتعامل مع كل دفعات الطلب:

| حالة الدفعة | الإجراء |
|---|---|
| `Success` | استرداد كامل + عكس التسوية |
| `Pending` | تحويلها إلى `Failed` |
| `Disputed` | إغلاق النزاع لصالح عدم التحصيل وتحويلها إلى `Failed` |

إذا كانت الدفعة بطاقة، يتم استرداد Stripe أولًا.  
إذا كانت محفظة، يُعاد المبلغ لمحفظة العميل.  
إذا كانت نقدًا، تُعكس تسوية المزوّد وتُسجّل الدفعة كـ `Refunded`، مع الحاجة لإعادة النقد يدويًا خارج النظام إن كان قد تم تحصيله.

---

## 8. Idempotency ومنع التكرار

### داخل النظام

- `Payments.IdempotencyKey` يمنع إنشاء نفس الدفعة مرتين عند إعادة إرسال الطلب.
- يمرر عبر `Idempotency-Key` header أو داخل الـ body، والهيدر له الأولوية.
- `RowVersion` يمنع تأكيد نفس الدفعة مرتين في نفس اللحظة.

### عند Stripe

```text
payment-intent-{paymentId}
refund-{paymentIntentId}
```

هذه المفاتيح تمنع Stripe من إنشاء PaymentIntent أو Refund جديد عند إعادة المحاولة بسبب Timeout.

### معالجة تكرار الأحداث

- `succeeded` على دفعة `Success` أو `Refunded` -> لا شيء.
- `canceled` على دفعة غير `Pending` -> لا شيء.
- `charge.refunded` على دفعة غير `Success` -> لا شيء.
- `payment_intent.payment_failed` -> يُتجاهل عن قصد للسماح بإعادة المحاولة على نفس PaymentIntent.

---

## 9. المسؤوليات في الكود

| الملف | المسؤولية |
|---|---|
| `PaymentsController.cs` | نقاط النهاية واستقبال الـ Webhook الخام |
| `CreatePaymentCommandHandler.cs` | إنشاء الدفعة والتحقق من الطلب والمبلغ |
| `CreateStripePaymentIntentCommandHandler.cs` | إنشاء/إعادة استخدام PaymentIntent |
| `HandleExternalPaymentWebhookCommandHandler.cs` | التحقق من الحدث وتوجيهه |
| `MarkPaymentAsSuccessCommandHandler.cs` | تأكيد الدفع، شحن المحفظة، وتسوية الطلب |
| `MarkPaymentAsFailedCommandHandler.cs` | تحويل الدفعة إلى Failed |
| `RefundPaymentCommandHandler.cs` | الاسترداد اليدوي |
| `OrderRefundService.cs` | استرداد دفعات الطلب وإلغاء الطلب |
| `OrderSettlementService.cs` | أرباح المزوّد وعمولة المنصة وعكسها |
| `StripePaymentGateway.cs` | تنفيذ Stripe والتحقق من التوقيع |
| `Payment.cs` | حالات الدفعة والانتقالات المسموحة |

---

## 10. الخلاصة

المعمارية تفصل بين أربع مسؤوليات:

1. **إنشاء الدفعة** داخل النظام.
2. **تنفيذ الدفع** لدى Stripe أو المحفظة أو نقدًا.
3. **تأكيد النتيجة** من مصدر موثوق.
4. **التسوية المالية** في معاملة واحدة مع التأكيد.

وهذا الفصل هو ما يمنع:

- اعتبار الدفع ناجحًا بمجرد طلب العميل.
- إضافة رصيد المحفظة قبل التأكيد.
- تسوية أرباح المزوّد مرتين.
- استرداد مبلغ دون عكس التسوية.
