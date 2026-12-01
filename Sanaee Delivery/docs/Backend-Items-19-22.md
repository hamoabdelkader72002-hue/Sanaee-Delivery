# تحسينات الـ Backend — البنود 19 إلى 22

## ملخص

تم تنفيذ البنود 19–22 مع الحفاظ على توافق الـ API مع `SanaeeUI` و`SanaeeAdmin` قدر الإمكان. التغييرات الكاسرة للمسارات القديمة لم تُطبّق؛ أُضيفت مسارات قياسية جديدة وبقيت المسارات القديمة كـ Aliases.

## البند 19 — تدقيق وفهارس واستعلامات Audit

- إعادة تسمية جدول `AduitLogs` إلى `AuditLogs` عبر Migration:
  - `20261107162054_RenameAuditLogsAndAddIndexes`
- إعادة تسمية `DbSet` من `AduitLogs` إلى `AuditLogs`.
- إضافة الفهارس:
  - `IX_AuditLogs_CreatedDate`
  - `IX_AuditLogs_EntityName_Action_IsSelfAction`
  - تأكيد وجود `IX_AuditLogs_PerformedById`
- تحسين البحث في `GetAuditLogsQueryHandler`:
  - إزالة تحويل `LogId` و`EntityId` إلى `string` داخل استعلام SQL.
  - عند إدخال بحث رقمي تتم المقارنة كأرقام مباشرة، مع بقاء البحث النصي في الحقول النصية.
- حساب ملخص الصفحة باستعلام واحد بدل أربع عمليات `Count` منفصلة.
- تصحيح معنى `AdminActions`: أصبحت تُحسب من نوع الفاعل `UserType.Admin` فقط، وليس من مجرد كون الإجراء غير ذاتي؛ لذلك إجراءات المزوّد لا تُحسب كإجراءات إدارية.

### اختبار القاعدة

تم تطبيق Migration على قاعدة البيانات المحلية، وأصبح الجدول والفهارس:

```text
AuditLogs
IX_AuditLogs_CreatedDate
IX_AuditLogs_EntityName_Action_IsSelfAction
IX_AuditLogs_PerformedById
PK_AuditLogs
```

## البند 20 — التفعيل والتعطيل للمزوّدين فقط

- `ActivateUserCommandHandler` و`DeActivateUserCommandHandler` يتحققان الآن من:
  - `user.Type == UserType.Provider`
- محاولة تفعيل أو تعطيل عميل/إدارة تُرجع `400 Bad Request` عبر `BadRequestException`.
- رسائل الخطأ:
  - «يمكن للإدارة تفعيل حسابات المزوّدين فقط.»
  - «يمكن للإدارة تعطيل حسابات المزوّدين فقط.»

## البند 21 — بيانات المزوّد، الرسائل، الاسترداد، والمحفظة

### بيانات المزوّد العامة

- إضافة Mapping صريح في `ProviderMappingProfile` لـ `ProviderDto`:
  - `ProviderId`
  - `NationalNumber`
  - `IsAvailable`
  - `FirstName` من `User.FirstName`
  - `LastName` من `User.LastName`
- `GetProviderByIdQueryHandler` يحمّل `User` باستخدام `Include`، بدل إرجاع أسماء فارغة.

### رسائل المحادثة

- الكود الحالي يحتوي بالفعل على:
  - `OrderBy(m => m.SentAt).ThenBy(m => m.Id)`
  - Pagination عبر `ToPagedListAsync`
- لا حاجة لتعديل إضافي؛ أضيف اختبار قائم للتأكد من ثبات ترتيب الصفحات.

### الاسترداد اليدوي

- `RefundPaymentCommandHandler` يسجل بالفعل `AuditLog` بإجراء `PaymentRefunded` مع الفاعل و`IP`/`UserAgent`.
- لا حاجة لتعديل إضافي.

### تعديل المحفظة الموقوفة

- إضافة `Wallet.AdjustForAdmin(decimal amount)`:
  - يعمل حتى لو كانت المحفظة موقوفة.
  - يمنع أن يصبح الرصيد سالبًا.
  - يستخدم للتصحيح الإداري فقط.
- `AdjustWalletBalanceCommandHandler` يستخدم الطريقة الجديدة بدل `Deposit`/`Withdraw`.
- حركة المحفظة الإدارية تُسجّل الآن بنوع `TransactionType.AdminAdjustment`.

### إزالة الحفظ المبكر

- إضافة Constructor لـ `WalletTransaction` يقبل كائن `Wallet` بدل `WalletId`.
- `OrderSettlementService.GetOrCreateWalletAsync` لم يعد ينفّذ `CompleteAsync` في منتصف العملية.
- عند إنشاء محفظة جديدة، تُحفظ المحفظة ومعاملاتها معًا عند نهاية العملية.

## البند 22 — تنظيف واجهة API

### مسارات قياسية جديدة مع الحفاظ على القديمة

| الوظيفة | المسار القياسي | المسار القديم المحفوظ |
|---|---|---|
| عنوان واحد | `GET /api/Addresses/details/{id}` | `GET /api/Addresses?Id={id}` |
| محفظة مستخدم | `GET /api/Wallets/{walletId}/user/{userId}` | `GET /api/Wallets/{userId}?WalletId={walletId}` |
| مستندات المزوّد | `GET /api/ProviderDocuments/approved/{providerId}` | `GET /api/ProviderDocuments/appoved/{providerId}` |
| التقييمات | `GET /api/Reviews/...` | `GET /api/Reviewes/...` |
| أسباب الإلغاء | `GET /api/CancellationReasons/...` | `GET /api/CancelationReason/...` |
| حركات المحفظة | `GET /api/WalletTransactions/...` | `GET /api/WalletTransaction/...` |

- `CreatedAtAction` في إنشاء العنوان والمحفظة تم تحديثه ليستخدم المسارات القياسية.
- إعادة تسمية داخلية:
  - `CreateWallt` → `CreateWallet`
  - `Withdrow` / `Wthdrow` → `Withdraw`
  - `DeletelReviewByAdmin` → `DeleteReviewByAdmin`
  - `CancelatoinReasones` → `CancellationReasons`
  - `Pymentes` → `Payments`
  - `Walletes` → `Wallets`
  - `Offeres` → `Offers`
  - `Orderes` → `Orders`
  - `Provideres` → `Providers`
  - `Reviewes` → `Reviews`
  - `WalletTransactiones` → `WalletTransactions`
- تحسين أنواع `ActionResult`:
  - `OrdersController.GetOrderById` → `ActionResult<GetOrderDto>`
  - `PaymentsController.GetAllPaymentsByAdmin` → `ActionResult<PagedResult<GetPaymentDto>>`
  - `ReviewsController.GetAllReviewsForAdmin` → `ActionResult<PagedResult<AdminReviewDto>>`
  - `ReviewsController.GetReviewsByRevieweeIdPaged` → `ActionResult<PagedResult<GetReviewsByRevieweeIdDto>>`
  - تحويل كل Endpoint كان معلنًا `ActionResult<int>` أو `ActionResult<T>` ويُرجع كائنًا (`id` + `message`) إلى `ActionResult`:
    - إنشاء التصنيف، الطلب، الدفعة، المستند، إعادة رفع المستند، المزوّد، سجل حالة المزوّد، التقييم، سبب الإلغاء، حركة المحفظة، العرض، الرسائل، وتعديل الطلب.
  - تصحيح `CreatedAtAction` في `OffersController.CreateOffer` ليستخدم اسم المعامل `OfferId`، وفي `ProvidersController.CreateProvider` ليستخدم `Id`، مع الحفاظ على شكل جسم الاستجابة القديم.
  - إرجاع `WalletsController.DepositByAdmin` و`WithdrawByAdmin` كـ `ActionResult` لأن الاستجابة كائن وليس `decimal`.

### أسماء المسارات القديمة

تم تنظيف الـ Namespaces والمجلدات الداخلية، لكن أسماء بعض الـ Controllers والمسارات القديمة بقيت كما هي لأن الواجهات الحالية تعتمد عليها، مع إضافة Aliases قياسية:

- `api/Reviewes` بقي متاحًا، وأُضيف `api/Reviews`.
- `api/CancelationReason` بقي متاحًا، وأُضيف `api/CancellationReasons`.
- `api/WalletTransaction` بقي متاحًا، وأُضيف `api/WalletTransactions`.

## التحقق

- `dotnet build "Sanaee Delivery.slnx"` نجح.
- `dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"` نجح: **72/72**.
- أضيفت اختبارات جديدة في:
  - `tests/Sanaee.Delivery.UnitTests/Backend/Items19To21Tests.cs`

## ملاحظات

- تحذيرات `NU1902/NU1903` الخاصة بحزمة `System.Security.Cryptography.Pkcs` 9.0.4 معروفة ولا تمنع البناء.
- أدوات EF `10.0.8` أقدم من Runtime `10.0.10`، لكنها تعمل.
- قاعدة البيانات لا تُهاجر تلقائيًا عند بدء التطبيق؛ يجب تطبيق Migrations يدويًا.
