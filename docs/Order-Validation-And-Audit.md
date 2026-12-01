# التحقق من إنشاء الطلب، ونسب الفاعل، والتدقيق الموحّد

## 1. التحقق من البيانات المرجعية عند إنشاء الطلب

`CreatedOrderCommandHandler` أصبح يتحقق قبل إنشاء الطلب من:

- وجود المستخدم وأنه من نوع `Customer`.
- وجود التصنيف وأنه غير محذوف وأن `IsActive = true`.
- وجود العنوان وأنه يخص نفس المستخدم.
- أن `VisitingTime` (إن أُرسل) في المستقبل وخلال سنة على الأكثر.

أي مرجع غير صالح يُرجع `400 Bad Request` عبر `BadRequestException`، ولا يصل إلى قاعدة البيانات ليُنتج خطأ FK غير معالج `500`.

الملف:
`src/Core/Application/Features/Orders/Commands/CreateOrder/CreatedOrderCommandHandler.cs`

## 2. الفاعل الحقيقي في سجل حالة الطلب

أُضيف حقل nullable إلى `OrderStatusHistory`:

```csharp
public UserType? PerformedByType { get; set; }
```

ويُسجّل الآن:

| العملية | الفاعل الافتراضي |
|---|---|
| إنشاء الطلب | العميل |
| بدء العمل (`InProgress`) | المزوّد صاحب العرض المقبول |
| إتمام العمل (`Complete`) | المزوّد صاحب العرض المقبول |
| إلغاء المزوّد | المزوّد |
| إلغاء الإدارة | الإدارة |
| إلغاء العميل | العميل |

يمكن تمرير `ActorId` و`ActorRole` صراحةً مع الأوامر، مع التحقق من أن الدور يطابق نوع العملية. عند غيابهما يُستنتج الفاعل من العرض المقبول أو من صاحب الطلب حسب الحالة.

الملفات الرئيسية:

- `src/Core/Application/Common/Services/OrderActorResolver.cs`
- `src/Core/Domain/Entities/OrderStatusHistory.cs`
- أوامر الإلغاء و`InProgressOrder` و`CompleteOrder`.

### Migration

```text
20261106190900_AddOrderStatusHistoryPerformedByType
```

تضيف عمود `PerformedByType` من نوع `nvarchar(50)` nullable إلى جدول `OrderStatusHistories`. الصفوف القديمة تبقى `NULL`.

## 3. سياق التدقيق الموحّد

أُضيف:

```csharp
public interface IAuditContext
{
    int? ActorId { get; }
    UserType? ActorRole { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
```

- التعريف في: `src/Core/Application/Common/Contracts/IAuditContext.cs`
- التنفيذ في: `src/Presentation/API/Services/HttpAuditContext.cs`
- التسجيل Scoped في `Program.cs` مع `AddHttpContextAccessor()`.

`HttpAuditContext` يقرأ:

- `ActorId` من `ClaimTypes.NameIdentifier` أو `sub`.
- `ActorRole` من `ClaimTypes.Role` أو `role`.
- `IpAddress` من `X-Forwarded-For` ثم `RemoteIpAddress`.
- `UserAgent` من هيدر الطلب.

### احتياطي التوافق

واجهة الإدارة الحالية لا ترسل `adminId` مع بعض عمليات المستخدم والتصنيف. لذلك `AuditActorResolver` يستخدم أول حساب `Admin` موجود فقط عند غياب:

1. الفاعل الصريح في الأمر.
2. الفاعل القادم من المصادقة.

هذا يمنع نسبة الإجراء لمستخدم عادي، ويُبقي الواجهة الحالية تعمل. عند تفعيل المصادقة ستكون الـ Claims هي المصدر الأول.

## 4. سجلات التدقيق المضافة أو المكتملة

- استرداد يدوي: `PaymentRefunded`.
- تغيير حالة الدفع: `PaymentConfirmed` / `PaymentFailed` مع تمييز عمليات الـ Webhook النظامية.
- تعديل رصيد المحفظة وتغيير حالتها: مع IP وUser-Agent.
- تغيير حالة مستند مزوّد: `EntityName.ProviderDocument` و`ActionType.DocumentStatusChanged`.
- تفعيل/تعطيل مستخدم: `EntityName.User` مع `Activate` / `DeActivate`.
- تعديل/تفعيل/تعطيل/حذف/استعادة تصنيف: `EntityName.Category`.

كما أصبح معالج تدقيق إلغاء الإدارة آمنًا عند غياب سبب الإلغاء، ويستخدم نصًا بديلًا بدل `NullReferenceException`.

## 5. ملاحظات تشغيلية

- طلب `ChangeDocumentStatus` يتطلب `AdminId` صراحةً في الـ Validator.
- أوامر `ActivateUser` / `DeActivateUser` وأوامر التصنيف تقبل `adminId` اختياريًا، مع الاحتياطي أعلاه.
- أوامر بدء/إتمام/إلغاء الطلب تقبل `actorId` و`actorRole` اختياريًا.
- تطبيق Migration على قاعدة البيانات:

```powershell
dotnet ef database update --project "src\Infrastructure\Persistence\Persistence.csproj" --startup-project "src\Presentation\API\API.csproj"
```

## 6. نتائج التحقق

- `dotnet build "Sanaee Delivery.slnx"` => `0 Errors`.
- `dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"` => `47/47` ناجحة.
- أُضيفت اختبارات لرفض التصنيف غير النشط، ورفض عنوان لا يخص المستخدم، وتسجيل المزوّد كفاعل في `InProgress`.
