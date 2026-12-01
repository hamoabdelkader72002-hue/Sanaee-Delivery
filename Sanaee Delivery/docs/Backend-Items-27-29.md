# البنود 27–29: المال والتسوية، سلامة العمليات، وتوحيد الأخطاء

## 27. المال والتسوية والتصفية

### سياسة المنصة من الإعدادات
- أُضيف `PlatformPolicyOptions` في `Core.Domain.Common` ويُقرأ من قسم `PlatformPolicy` في `appsettings.json`:
  - `CommissionRate` — نسبة عمولة المنصة، والقيمة الافتراضية `0.10`.
  - `CashOtpLifetimeHours` — صلاحية رمز التحقق للدفع النقدي، والافتراضية `24`.
  - `CashOtpMaxAttempts` — عدد محاولات رمز الدفع النقدي، والافتراضي `5`.
  - `AllowNegativeProviderBalanceOnRefund` — السماح برصيد مزوّد سالب عند الاسترداد، والافتراضي `true`.
- يتم التحقق من القيم عند بدء التشغيل عبر `ValidateOnStart`.
- بقي `PlatformPolicy` واجهة ثابتة للاستخدام داخل النطاق، لكنه يُهيأ من الإعدادات عند بدء التطبيق.
- لم تعد نسبة `10%` ولا مدة `24` ساعة ثوابت مكتوبة داخل منطق العمولة أو الدفع.

### توحيد التقريب المالي
- أُضيف `Money` ككائن قيمة/مساعد موحّد:
  - التقريب إلى منزلتين عشريتين.
  - `MidpointRounding.AwayFromZero`.
  - رفض القيم السالبة عند الحاجة عبر `NormalizePositiveAmount`.
- تم تطبيق نفس التقريب في:
  - `Wallet`
  - `WalletTransaction`
  - `Payment`
  - `Order`
  - `Offer`
  - `OrderAmendment`
  - `CreatePaymentCommandHandler`
- الهدف: منع فروق الكسور بين الحسابات والمحفظة والتسوية.

### سياسة الرصيد السالب عند الاسترداد
- `OrderRefundService` يقرأ `AllowNegativeProviderBalanceOnRefund`.
- عند `true`: يُنفّذ استرداد العميل دائمًا، وقد يصبح رصيد المزوّد سالبًا، ويظهر كدين في تقرير التسوية.
- عند `false`: يُرفض عكس تسوية المزوّد إذا لم يكن رصيده كافيًا، مع إبقاء العملية ذرّية.
- المسار الافتراضي هو `true` حتى لا يتعطّل استرداد العميل بسبب رصيد مزوّد غير كافٍ.

### تقرير التسوية المالية
- أُضيف:
  - `GetFinancialReconciliationQuery`
  - `GetFinancialReconciliationQueryHandler`
  - `GetFinancialReconciliationQueryValidator`
  - `GetFinancialReconciliationDto`
- المسار:
  - `GET /api/Payments/admin/reconciliation?fromDate=&toDate=`
- يعرض التقرير:
  - إجمالي الدفعات، وإجمالي الناجح، وإجمالي المسترد.
  - المبالغ الناجحة غير المسوّاة (`SettledAt == null`).
  - إجمالي أرصدة المحافظ.
  - أرصدة المزوّدين السالبة كدين.
  - توزيع الدفعات حسب النوع والحالة.
  - حركات المحافظ حسب النوع.
  - سياسة الرصيد السالب الفعّالة.
- الفلترة الزمنية اختيارية وتُطبق على `CreatedAt`.

### فلاتر شاشات المدفوعات والمحافظ
- المدفوعات (`GET /api/Payments/admin`):
  - `type`
  - `status`
  - `fromDate`
  - `toDate`
- المحافظ (`GET /api/Wallets/admin`):
  - `isActive`
  - `userType`
  - `fromDate`
  - `toDate`
- حركات المحافظ:
  - `type`
  - `fromDate`
  - `toDate`
- كل الفلاتر اختيارية، والمسارات القديمة تعمل بدونها.

## 28. سلامة العمليات

### تحديث `Order.UpdatedAt`
تم تحديث `UpdatedAt` عند كل انتقال حالة مؤثر:
- `AcceptOffer`
- `ApplyAmendment`
- `StartWork`
- `Complete`
- `CancelByCustomer`
- `CancelByProvider`
- إلغاء الطلب من الإدارة

### التحقق عند إنشاء الطلب
`Order.Create` / `CreatedOrderCommandHandler` يتحقق من:
- وجود المستخدم وأنه من نوع `Customer`.
- وجود التصنيف وأنه نشط.
- أن العنوان موجود ويخص نفس المستخدم.
- أن `VisitingTime` في المستقبل عند إرساله.

### العروض
- يُرفض `Offer.MaterialCost` السالب.
- يبقى تاريخ انتهاء العرض إلزاميًا.
- عند قبول العرض يصبح العرض مفتوحًا بلا تاريخ انتهاء وفق السلوك المعتمد سابقًا.

### منع التكرار
- `CreateCustomer` يرفض البريد الإلكتروني المسجل مسبقًا، إضافة إلى فحص الهاتف الموجود.
- `CreateProvider` يرفض البريد الإلكتروني المسجل مسبقًا، إضافة إلى فحص الهاتف والبيانات الأخرى.
- `CreateCategory` يرفض اسم تصنيف موجود مسبقًا بعد التطبيع `Trim + ToLowerInvariant`.
- منع تكرار التصنيف على مستوى الـ Handler فقط، بدون فهرس قاعدة بيانات جديد.

### العناوين والهواتف
- `GetUserAddresses` يعيد `200` مع قائمة فارغة عند عدم وجود عناوين.
- `GetUserPhones` يعيد `200` مع قائمة فارغة عند عدم وجود هواتف.
- `GetDefaultAddress` يعيد `200` مع `null` عند عدم وجود عنوان، أو أول عنوان متاح كبديل.
- `GetDefaultPhone` يعيد `200` مع `null` عند عدم وجود هاتف، أو أول هاتف متاح كبديل.
- عند حذف العنوان/الهاتف الافتراضي:
  - يُفكّ علم `IsDefault` عن العنصر القديم ويُحفظ أولًا.
  - يُختار بديل من عناصر نفس المستخدم ويُجعل افتراضيًا.
  - يُحذف العنصر القديم في حفظ ثانٍ.
  - العملية كلها داخل `ExecuteInTransactionAsync`.
- الحفظ على مرحلتين مقصود لتجنب تعارض الفهرس الفريد `UX_Addresses_UserId_Default` و`UX_UserPhones_UserId_Default`.

## 29. توحيد رسائل الأخطاء

### أكواد ثابتة للعميل
- أُضيف `Core.Application.Common.Errors.ErrorCodes`.
- كل استثناء تطبيقي يحمل خاصية `Code`:
  - `BadRequestException`
  - `ConflictException`
  - `NotFoundException`
  - `ForbiddenAccessException`
  - `ExternalServiceException`
  - `DomainException`
- أكواد رئيسية:
  - `VALIDATION_FAILED`
  - `BAD_REQUEST`
  - `NOT_FOUND`
  - `CONFLICT`
  - `FORBIDDEN`
  - `AUTH_ACCOUNT_INACTIVE`
  - `CONCURRENCY_CONFLICT`
  - `UNIQUE_CONSTRAINT`
  - `EXTERNAL_SERVICE_UNAVAILABLE`
  - `DATABASE_ERROR`
  - `DOMAIN_ERROR`
  - `INTERNAL_SERVER_ERROR`
  - `AUTH_PHONE_ALREADY_EXISTS`
  - `AUTH_EMAIL_ALREADY_EXISTS`
  - `CATEGORY_NAME_ALREADY_EXISTS`
  - `ORDER_CATEGORY_INACTIVE`
  - `ORDER_ADDRESS_NOT_OWNED`
  - `ORDER_VISITING_TIME_INVALID`
  - `WALLET_ALREADY_EXISTS`

### ملف الموارد العربي
- أُضيف `Core.Application.Resources.ErrorMessages.resx`.
- أُضيف `LogicalName` صريح في `Application.csproj`:
  `Core.Application.Resources.ErrorMessages.resources`
- تم اختبار تحميل المورد فعليًا داخل اختبار الوحدة.
- الرسائل المشتركة وأخطاء النطاق أصبحت عربية في:
  - `GlobalExceptionHandler`
  - `NotFoundException`
  - `ForbiddenAccessException`
  - `ExternalServiceException`
  - رسائل الـ Handlers الرئيسية
  - رسائل التحقق في `FluentValidation`
- تم تحويل رسائل `WithMessage` الإنجليزية إلى العربية، بما فيها رسائل الصفحات والتواريخ والمدفوعات والمحافظ.

### توسيع التوطين لرسائل النجاح والإشعارات
- أُضيف `Core.Application.Resources.UserMessages.resx` مع `UserMessages.cs`، وله `LogicalName` صريح في `Application.csproj`.
- نُقلت رسائل النجاح الإنجليزية من الـ Controllers إلى الموارد العربية، وتشمل:
  - إنشاء التصنيف، سبب الإلغاء، العنوان، العرض، الرسالة، العميل، الفني.
  - التقييم، سجل حالة الفني، المستند، حركة المحفظة، الدفعة، الطلب.
  - تحديث الهاتف، تصنيف الفني، المحفظة.
- نُقلت نصوص الإشعارات من الـ Handlers إلى الموارد العربية:
  - عرض جديد / قبول العرض.
  - إلغاء الطلب بواسطة العميل أو الإدارة.
  - اعتذار المزوّد عن الطلب.
  - رسالة جديدة / تسجيل صوتي جديد.
- أصبحت مراجع الدفع الداخلية عربية:
  - `دفع داخلي من المحفظة`
  - `رسوم اشتراك مدفوعة من المحفظة`
- تُرجمت رسالة السجل في `MarkAsReadCommandHandler` إلى العربية.
- النصوص الإنجليزية المتبقية تقنية فقط ولا تُعرض للمستخدم:
  - أنماط أخطاء قاعدة البيانات في `DbUpdateExceptionExtensions`.
  - وصف Swagger ورسائل التحقق من إعدادات بدء التشغيل.

### شكل استجابة الخطأ
- `ProblemDetails` يعيد:
  - `title` عربيًا.
  - `detail` عربيًا.
  - `status`.
  - `extensions.code` كودًا ثابتًا.
  - `extensions.correlationId`.
- `ValidationProblemDetails` يعيد:
  - `code = VALIDATION_FAILED`.
  - أخطاء الحقول برسائل عربية.
- لا تعتمد الواجهة على نص الرسالة؛ يمكنها الاعتماد على `code`.

## التحقق النهائي

```text
dotnet build "Sanaee Delivery.slnx"
Build succeeded. 0 Error(s)

dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"
Passed: 89, Failed: 0, Skipped: 0
```

### اختبارات مضافة
- تقريب `Money` باتجاه `AwayFromZero`.
- تحميل موارد الأخطاء العربية وأكواد الاستثناءات.
- تحميل موارد رسائل المستخدم العربية والتحقق من تنسيق نصوص الإشعارات.
- تحديث `Order.UpdatedAt` عند البدء والإكمال والإلغاء.
- رفض `MaterialCost` السالب.
- إعادة تعيين العنوان الافتراضي عند الحذف.
- إعادة تعيين الهاتف الافتراضي عند الحذف.
- منع تكرار اسم التصنيف.
- منع تكرار بريد العميل.
- منع تكرار بريد المزوّد.
- إرجاع قوائم فارغة/`null` للعناوين والهواتف.
- تقرير التسوية وإظهار رصيد المزوّد السالب.
- فلترة المدفوعات حسب النوع والحالة.
- فلترة المحافظ حسب نوع المستخدم والحالة.

## ملاحظات

- لم تُجرَ أي تعديلات على `SanaeeUI` أو `SanaeeAdmin`.
- لم يُضف أي Migration جديد في هذه البنود؛ لا توجد تغييرات مخطط مطلوبة.
- المسارات القديمة ما زالت مدعومة، بما فيها `api/Reviewes` و`api/CancelationReason` و`api/WalletTransaction` و`appoved`.
- اختبار Stripe الحقيقي غير ممكن لأن مفاتيح Stripe الحقيقية مستثناة.
- اختبار SMS الحقيقي غير متاح؛ الاختبارات تستخدم `FakeSmsSender`.
- تحذيرات `NU1902/NU1903` الخاصة بحزمة `System.Security.Cryptography.Pkcs 9.0.4` ما زالت موجودة ولا تمنع البناء.
- تحذيرا `AV0015/AV0016` متعلقان بإعدادات API Versioning ولا يؤثران على التوافق.
