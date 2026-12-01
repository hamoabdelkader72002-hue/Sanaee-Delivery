# البنود 23–26: التشغيل والمراقبة، البنية، الفهارس، والوقت

## 23. التشغيل والمراقبة

### Swagger / OpenAPI
- أُضيفت حزمة `Swashbuckle.AspNetCore` مع `ConfigureSwaggerOptions`.
- يتم إنشاء مستند Swagger لكل إصدار API مسجل.
- Swagger UI متاح في بيئة التطوير على:
  - `/swagger`
  - `/swagger/v1/swagger.json`

### Health Checks
- أُضيف `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`.
- فحص قاعدة البيانات مسجل باسم `database` مع Tag باسم `ready`.
- المسارات:
  - `/health` — الفحص الافتراضي.
  - `/health/ready` — فحوص الجاهزية، وتشمل قاعدة البيانات.
  - `/health/live` — فحص الحياة فقط.

### API Versioning
- أُضيفت حزمتا `Asp.Versioning.Mvc` و`Asp.Versioning.Mvc.ApiExplorer`.
- الإصدار الافتراضي هو `1.0` مع `AssumeDefaultVersionWhenUnspecified = true`، لذلك المسارات القديمة تعمل بدون تغيير.
- أُضيف `[ApiVersion("1.0")]` إلى جميع الـ Controllers.
- يمكن تحديد الإصدار عبر Query String، مثل:
  - `/api/Categories?api-version=1.0`

### CorrelationId
- أُضيف `CorrelationIdMiddleware` قبل `UseExceptionHandler`.
- يقرأ `X-Correlation-ID` أو `X-Correlation-Id` أو `X-Request-Id`، وينشئ قيمة عند غيابها.
- يعيد القيمة في هيدر الاستجابة `X-Correlation-ID`.
- يضبط `HttpContext.TraceIdentifier` ويضيف `CorrelationId` إلى نطاق التسجيل.
- `GlobalExceptionHandler` يعيد نفس القيمة داخل استجابة الخطأ.

### LoggingBehavior
- تم تسجيل `LoggingBehavior<TRequest>` كـ `IRequestPreProcessor<>`.
- يسجل الأوامر بمستوى `Information`، والاستعلامات بمستوى `Debug` لتقليل الضوضاء.
- يضمّن `UserId` و`CorrelationId` في السجل.
- تمت إضافة `HttpCurrentUserService` لتوفير `ICurrentUserService` المطلوب من الـ Behavior.

### RequestAborted
- أُضيف `RequestAbortedSender` كتغليف لـ `ISender`.
- يمرر `HttpContext.RequestAborted` تلقائيًا إلى MediatR عندما لا يمرر الـ Controller رمز إلغاء صريحًا.
- يحترم أي `CancellationToken` يمرره المستدعي.
- لا يحتاج تعديل كل Controller للحفاظ على سلوك موحد.

## 24. البنية والاعتماديات

### Program.cs
- أُزيل تسجيل `AddControllers()` المكرر.
- لا يوجد تسجيل مكرر لـ `AddDbContext`؛ التسجيل موجود مرة واحدة في `Persistence/DependencyInjection.cs`.
- إعدادات JSON وSwagger وVersioning وHealth Checks أصبحت في مكان واحد.

### إدارة الحزم المركزية
- أُضيف `Directory.Packages.props` مع `ManagePackageVersionsCentrally=true`.
- أُزيلت خصائص `Version` من ملفات المشاريع.
- أُضيفت الحزم الجديدة إلى الإدارة المركزية:
  - `Swashbuckle.AspNetCore`
  - `Asp.Versioning.Mvc`
  - `Asp.Versioning.Mvc.ApiExplorer`
  - `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`

### IUnitOfWork والـ Transactions
- `IUnitOfWork` يوفر بالفعل:
  - `ExecuteInTransactionAsync(Func<CancellationToken, Task>, ...)`
  - `ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>>, ...)`
- تم التحقق من استخدامها وعدم الحاجة إلى API transaction إضافي.

### BaseRepository وNo-Tracking
- أُضيفت:
  - `GetQueryableAsNoTracking()`
  - `GetQueryableAsNoTrackingSplitQuery()`
- تم تحويل استعلامات القراءة داخل `Features/**/Queries` لاستخدام `GetQueryableAsNoTracking()`.
- استعلامات الكتابة بقيت على `GetQueryable()` المتتبع لتجنب كسر تحديث الكيانات.

### UnitOfWork بدون Reflection
- `UnitOfWork.Repository<TEntity>()` أصبحت تنشئ `BaseRepository<TEntity>` مباشرة.
- تمت إزالة `Activator.CreateInstance` و`MakeGenericType`.

### DbInitializer وSeed
- أُعيد تفعيل `DbInitializer` بشكل آمن:
  - يطبق الـ Migrations فقط عند `Database:ApplyMigrationsOnStartup=true`.
  - يشغّل الـ Seeders فقط عند `Database:RunSeedersOnStartup=true`.
- أُضيفت واجهة `IDataSeeder` لتسجيل Seeders متعددة.
- أُضيف `LookupDataSeeder` كـ Seed idempotent لأسباب الإلغاء الأساسية عند فراغ الجدول.
- الإعدادات مفعّلة في `appsettings.Development.json` فقط.

## 25. قاعدة البيانات والفهارس

تمت إضافة/تعديل الفهارس التالية في Migration واحدة:

| الجدول | الفهرس | النوع |
|---|---|---|
| `UserPhones` | `UX_UserPhones_PhoneNumber` | Unique |
| `UserPhones` | `UX_UserPhones_UserId_Default` | Unique Filtered `IsDefault=1` |
| `ProviderDocuments` | `(ProviderId, Type)` | Unique (موجود مسبقًا) |
| `Offers` | `UX_Offers_OrderId_ProviderId_NonCancelledRejected` | Unique Filtered `Status <> Cancelled AND Status <> Rejected` |
| `Payments` | فهرس الدفعات المفتوحة `(OrderId)` | Unique Filtered (موجود مسبقًا) |
| `Addresses` | `UX_Addresses_UserId_Default` | Unique Filtered `IsDefault=1 AND IsDeleted=0` |
| `Messages` | `IX_Messages_OrderId_SentAt` | Non-Unique |
| `Orders` | `IX_Orders_Status_CreatedAt` | Non-Unique |
| `Payments` | `IX_Payments_Status_CreatedAt` | Non-Unique |
| `WalletTransactions` | `IX_WalletTransactions_WalletId_CreatedAt` | Non-Unique |
| `AuditLogs` | فهارس البند 19 | موجودة مسبقًا |

### التحقق قبل التطبيق
تم فحص قاعدة `Sanaee_Delivery` ولم توجد تكرارات في:
- `UserPhones.PhoneNumber`
- `ProviderDocuments(ProviderId, Type)`
- `Offers(OrderId, ProviderId)` للعروض غير الملغاة/المرفوضة
- `Payments(OrderId)` للدفعات المفتوحة
- `Addresses(UserId)` للعنوان الافتراضي
- `UserPhones(UserId)` للهاتف الافتراضي

### Migration المطبقة
- `20261108153953_AddPerformanceIndexesAndConstraints`
- تم تطبيقها بنجاح على قاعدة `Sanaee_Delivery`.

ملاحظة: SQL Server لا يقبل `NOT IN` داخل Filtered Index، لذلك استُخدم:
`[Status] <> N'Cancelled' AND [Status] <> N'Rejected'`.

## 26. الوقت والمناطق الزمنية

### JSON
- أُضيف `UtcDateTimeJsonConverter` و`UtcNullableDateTimeJsonConverter`.
- كل `DateTime` في استجابات JSON يظهر بتوقيت UTC مع لاحقة `Z`.
- القيم القادمة بدون منطقة زمنية تُعامل كـ UTC.
- مثال تم التحقق منه:
  `2026-09-26T10:23:58.0364109Z`

### قاعدة البيانات
- أُضيف Value Converter في `AppDbContext` لكل خصائص `DateTime` و`DateTime?`.
- عند القراءة من SQL Server يتم ضبط `Kind=Utc` بدل `Unspecified`.
- عند الحفظ يتم تطبيع القيم المحلية إلى UTC.
- التخزين يبقى UTC، والعرض المحلي مسؤولية الواجهة.

### TimeProvider
- أُضيف `SystemClock` في `Core.Domain.Time` كمركز موحد للوقت.
- يعتمد على `TimeProvider` ويمكن استبداله في الاختبارات.
- تم استبدال `DateTime.UtcNow` في طبقات التطبيق والبنية والـ API بـ `SystemClock.UtcNow`.
- تم تسجيل `TimeProvider.System` في DI للاستخدام المستقبلي.
- استُثني فلتر استعلام `OfferConfiguration` لأنه يحتاج تعبيرًا قابلًا للترجمة إلى SQL (`DateTime.UtcNow`).

## التحقق النهائي

```text
dotnet build "Sanaee Delivery.slnx"
Build succeeded. 0 Error(s)

dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"
Passed: 75, Failed: 0, Skipped: 0

GET /swagger/v1/swagger.json -> 200
GET /health -> 200 Healthy
GET /health/ready -> 200 Healthy
GET /health/live -> 200 Healthy
GET /api/Categories?api-version=1.0 -> 200
X-Correlation-ID -> يعيد القيمة المرسلة
DateTime في /api/AuditLogs -> ينتهي بـ Z
```

## ملاحظات
- لم يتم تعديل `SanaeeUI` أو `SanaeeAdmin`.
- المسارات القديمة ما زالت مدعومة؛ إضافة الإصدار لا تغيّر شكل المسار.
- تحذيرات `NU1902/NU1903` الخاصة بحزمة `System.Security.Cryptography.Pkcs 9.0.4` ما زالت موجودة ولا تمنع البناء.
- EF Tools `10.0.8` أقدم من Runtime `10.0.10`، لكنها عملت بشكل صحيح.
