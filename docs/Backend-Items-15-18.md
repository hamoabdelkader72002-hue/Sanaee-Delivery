# تحسينات الـ Backend — البنود 15 إلى 18

## 15. التحكم في التزامن

### ما كان موجودًا بالفعل
- `Payment.RowVersion` كان مضافًا ومُعرّفًا كـ `IsRowVersion()`.
- كان هناك فهرس فريد مفلتر يمنع أكثر من دفعة مفتوحة لنفس الطلب:
  `UX_Payments_OrderId_OpenOrderPayment`.
- `CreatePaymentCommandHandler` كان يلتقط `DbUpdateException` ويعيد `409`.

### ما تمت إضافته
- `RowVersion` إلى `Order` وإلى `OrderAmendment` مع تعريف `IsRowVersion()`.
- فهرس فريد مفلتر يمنع وجود طلبَي تعديل معلّقين لنفس الطلب:
  `UX_OrderAmendments_OrderId_Pending`.
- التقاط `DbUpdateConcurrencyException` وإرجاع `409 Conflict` برسالة عربية واضحة في:
  - `AcceptOfferCommandHandler` (قبول عرضين متزامنين).
  - `CreatePaymentCommandHandler` (تزامن الدفعة أو المحفظة).
  - `RespondToOrderAmendmentCommandHandler` (الرد على نفس التعديل مرتين).
  - `RequestOrderAmendmentCommandHandler` (محاولة إنشاء طلبَي تعديل معلّقين بالتزامن).
- أي عملية أخرى تعدّل `Order` أو `OrderAmendment` سيحوّلها معالج الأخطاء العام إلى `409` بدل `500`.

### ملاحظة
- `RowVersion` لا يُرسل من العميل؛ EF Core يستخدم القيمة الأصلية التي قرأها عند تحميل الكيان.
- لا يزال الفهرس الفريد المفلتر للدفعة المفتوحة هو خط الدفاع الذري في قاعدة البيانات.

---

## 16. طابور الإشعارات الدائم (Notification Outbox)

### ما تم استبداله
- تم حذف `INotificationQueue` و`NotificationQueue` (طابور `Channel` غير محدود في الذاكرة).
- لم يعد الإشعار يُفقد عند إعادة تشغيل التطبيق.

### التصميم الجديد
- إضافة كيان `NotificationOutboxMessage` وجدول `NotificationOutboxMessages`.
- `NotificationService` يحفظ الإشعار في قاعدة البيانات قبل محاولة إرساله.
- `NotificationBackgroundService` يقرأ الرسائل غير المعالجة على دفعات، ويحاول إرسالها.
- عند الفشل:
  - يزيد `AttemptCount`.
  - يحفظ `LastError`.
  - يؤجل المحاولة بتأخير متزايد: `5s, 10s, 20s, ...` بحد أقصى 10 دقائق.
  - بعد 10 محاولات ينقل الرسالة إلى `IsDeadLettered = true`.
- وضع `Notifications:Provider = log` يُعتبر نجاحًا (تسجيل فقط) حتى لا تتكرر المحاولات بلا نهاية في التطوير.
- `NotificationDeliveryService.DeliverAsync` أصبح يعيد `bool` لتمييز النجاح من الفشل القابل لإعادة المحاولة.

### ملاحظات
- النظام يضمن **at-least-once** وليس exactly-once؛ قد يتكرر إشعار نادرًا إذا فشل الحدث بعد حفظ الإشعار.
- المعالج مصمم لنسخة API واحدة. عند تشغيل أكثر من نسخة يلزم قفل موزّع أو `SKIP LOCKED` حسب قاعدة البيانات.

---

## 17. معالجة الأخطاء

تم تحديث `GlobalExceptionHandler`:

- تسجيل كل استثناء مع `CorrelationId`.
- `CorrelationId` يُقرأ من `X-Correlation-ID` أو `HttpContext.TraceIdentifier`.
- إضافة `X-Correlation-ID` إلى الاستجابة.
- إضافة `code` و`correlationId` إلى `ProblemDetails.Extensions`.
- تحويل `DomainException` من `406` إلى `400`.
- `InvalidOperationException` ترجع `500` برسالة عامة دون كشف نص الاستثناء.
- `DbUpdateConcurrencyException` ترجع `409`.
- `DbUpdateException` الناتج عن قيد فريد يرجع `409`، وغير ذلك يرجع `500` برسالة عامة.
- `ValidationException` ترجع `400` مع أخطاء الحقول.
- `NotFoundException` 404، `BadRequestException` 400، `ConflictException` 409،
  `ForbiddenAccessException` 403، `ExternalServiceException` 503.

### أكواد الأخطاء
`VALIDATION_FAILED`, `NOT_FOUND`, `BAD_REQUEST`, `CONFLICT`,
`CONCURRENCY_CONFLICT`, `UNIQUE_CONSTRAINT`, `DATABASE_ERROR`,
`EXTERNAL_SERVICE_UNAVAILABLE`, `INVALID_OPERATION`, `DOMAIN_ERROR`,
`FORBIDDEN`, `UNHANDLED_ERROR`.

---

## 18. استعلامات الإدارة والسجلات المحذوفة

- `GetAllOrdersForAdminQueryHandler` يستخدم `IgnoreQueryFilters()`.
- `GetAllProvidersQueryHandler` يستخدم `IgnoreQueryFilters()`.
- `GetProviderByIdForAdminQureyHandler` يستخدم `IgnoreQueryFilters()`.
- أضيفت علامات الحذف إلى الـ DTOs:
  - `GetAllOrdersDto`: `IsUserDeleted`, `IsCategoryDeleted`, `IsAddressDeleted`.
  - `GetAllProvidersDto`: `IsUserDeleted`.
  - `GetProviderForAdminDto`: `IsUserDeleted`.

بهذا تظهر الطلبات والمزوّدون للإدارة حتى لو كان العميل أو التصنيف أو العنوان محذوفًا حذفًا ناعمًا، مع إمكانية تمييز ذلك في الواجهة.

---

## Migration

- `20261107152054_AddConcurrencyTokensAndNotificationOutbox`
  - `Orders.RowVersion` (rowversion).
  - `OrderAmendments.RowVersion` (rowversion).
  - جدول `NotificationOutboxMessages` وفهارسه.
- `20261107152309_AddUniquePendingOrderAmendmentIndex`
  - الفهرس الفريد المفلتر `UX_OrderAmendments_OrderId_Pending`.
- تم تطبيق الـ Migrations على قاعدة البيانات بنجاح.

---

## التحقق

```bash
dotnet build "Sanaee Delivery.slnx" --nologo -v q
dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj" --nologo -v q
```

النتيجة:
- Build: `0 Error(s)`.
- Tests: `67/67` ناجحة.
