# البند 30: الاختبارات والجاهزية

## الهدف

رفع جاهزية الـ Backend قبل النشر عبر:

- اختبارات تكامل لأهم المسارات المالية والتشغيلية.
- اختبارات تزامن حقيقية للدفع والاسترداد.
- اختبارات عقد (Contract) على API عبر HTTP.
- خط CI يبني ويشغّل كل الاختبارات قبل أي نشر.

---

## 1. اختبارات التكامل

الملف: `tests/Sanaee.Delivery.UnitTests/Integration/CriticalFlowIntegrationTests.cs`

تعمل على قاعدة SQLite حقيقية مع نفس `DbContext` و`UnitOfWork` المستخدمين في التطبيق، وتغطي:

| الاختبار | ما يتحقق منه |
|---|---|
| `CreateOffer_PersistsPendingOfferWithExpiry` | إنشاء عرض بحالة Pending مع تاريخ انتهاء، وحفظ التكلفة والمواد. |
| `AcceptOffer_SetsAgreedAmount_AndRejectsCompetingOffers` | قبول عرض يحدّث حالة الطلب والقيمة المتفق عليها، ويرفض العروض المنافسة، ويجعل العرض المقبول مفتوحًا بلا تاريخ انتهاء. |
| `CashPayment_StaysPendingUntilCodeConfirmed_ThenSettlesAndAudits` | الدفع النقدي يبقى Pending حتى تأكيد الرمز، ثم تُسوّى أرباح المزوّد (بعد العمولة) ويُسجّل التدقيق. |
| `WalletPayment_DebitsCustomer_SettlesProvider_AndIsIdempotent` | خصم المحفظة، تسوية المزوّد، ومنع تكرار الدفع بنفس `IdempotencyKey`. |
| `CustomerCancellation_RefundsWalletPayment_AndReversesSettlement` | إلغاء الطلب يسترد المبلغ للمحفظة، يعكس تسوية المزوّد، ويُسجّل التدقيق وحالة الطلب. |

---

## 2. اختبارات التزامن

الملف: `tests/Sanaee.Delivery.UnitTests/Concurrency/PaymentAndRefundConcurrencyTests.cs`

تعمل على **ملف SQLite مشترك** مع أكثر من `DbContext`/`UnitOfWork` مستقل، وليس على اتصال `:memory:` معزول:

| الاختبار | السيناريو |
|---|---|
| `ConcurrentPaymentConfirmation_CreditsWalletOnce` | تأكيد نفس الدفع من عمليتين متزامنتين → إيداع واحد فقط ورصيد صحيح. |
| `ConcurrentRefund_ReversesWalletAndSettlementOnce` | استرداد نفس الدفع من عمليتين متزامنتين → استرداد واحد وعكس تسوية واحد. |
| `ConcurrentPaymentCreation_WithSameIdempotencyKey_CreatesOnePayment` | إنشاء دفعتين متزامنتين بنفس المفتاح → دفعة واحدة فقط وخصم واحد. |

### محاكاة `RowVersion` على SQLite

SQLite لا يولّد أعمدة `rowversion` تلقائيًا كما يفعل SQL Server. لذلك أُضيف:

- `tests/Sanaee.Delivery.UnitTests/Infrastructure/SqliteRowVersionInterceptor.cs`

هذا الـ Interceptor يعمل **في الاختبارات فقط** ويضع قيمة جديدة لعمود `RowVersion` عند الإضافة والتعديل، فتصبح جملة `UPDATE` شرطية بالقيمة الأصلية، ويُكشف التعارض بنفس سلوك SQL Server.

> لم يتم تغيير إعدادات قاعدة الإنتاج ولا الموديل الفعلي.

---

## 3. اختبارات عقد API

الملفات:

- `tests/Sanaee.Delivery.UnitTests/Contract/ApiWebApplicationFactory.cs`
- `tests/Sanaee.Delivery.UnitTests/Contract/ApiContractTests.cs`

تستخدم `WebApplicationFactory<Program>` لتشغيل الـ API فعليًا عبر HTTP، مع:

- استبدال SQL Server بـ SQLite داخلية.
- تعطيل الخدمات الخلفية (Notification/Outbox) أثناء الاختبار.
- عدم استخدام مفاتيح Stripe حقيقية.

التغطية:

| الاختبار | ما يتحقق منه |
|---|---|
| `GetCategories_ReturnsPagedJsonContract` | شكل استجابة `PagedResult` (`items`, `pageNumber`, `pageSize`, `totalCount`). |
| `GetOrder_WithInvalidId_ReturnsValidationProblemWithStableCode` | `400` + `application/problem+json` + كود `VALIDATION_FAILED`. |
| `GetOrder_WhenMissing_ReturnsNotFoundProblemWithStableCode` | `404` + كود `NOT_FOUND` + رسالة عربية. |
| `LiveHealthCheck_ReturnsHealthy` | `/health/live` يرجع `200 Healthy`. |
| `ErrorResponses_IncludeCorrelationId` | تمرير `X-Correlation-ID` وإعادته في الهيدر وفي `ProblemDetails`. |

---

## 4. خط CI

الملف: `.github/workflows/ci.yml`

### Job البناء والاختبار

يعمل عند `push` و`pull_request` و`workflow_dispatch`:

1. `dotnet restore`
2. `dotnet build --configuration Release`
3. `dotnet test --configuration Release` مع حفظ نتائج `.trx`
4. رفع نتائج الاختبارات كـ Artifact
5. `dotnet publish` للـ API ورفع مخرجات النشر كـ Artifact

أي فشل في البناء أو أي اختبار يوقف الخط فورًا.

### Job النشر

- يعتمد على `build-test` عبر `needs: build-test`.
- لا يعمل إلا من الفرع `main`.
- **معطّل افتراضيًا** لحين ضبط متغيرات المستودع:

| المتغير | الوظيفة |
|---|---|
| `DEPLOY_ENABLED` | `true` لتفعيل النشر. |
| `DEPLOY_COMMAND` | أمر النشر الخاص ببيئة الاستهداف. |

بهذا لا يمكن النشر قبل نجاح البناء والاختبارات.

---

## 5. طريقة التشغيل محليًا

```powershell
dotnet build "Sanaee Delivery.slnx"
dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj"
```

تشغيل نوع واحد فقط:

```powershell
dotnet test "tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj" `
  --filter "FullyQualifiedName~PaymentAndRefundConcurrencyTests"
```

---

## 6. نتيجة التحقق

| البند | النتيجة |
|---|---|
| بناء الحل | `0 Error(s)` |
| إجمالي الاختبارات | **102/102 ناجح** |
| اختبارات التكامل الجديدة | 5/5 |
| اختبارات التزامن الجديدة | 3/3 (ثابتة عبر 5 تشغيلات متتالية) |
| اختبارات العقد الجديدة | 5/5 |

---

## 7. ملاحظات

- اختبارات التزامن تستخدم SQLite لمحاكاة التعارض؛ ضمان الإنتاج الفعلي يبقى `rowversion` في SQL Server.
- لا توجد اختبارات Stripe حقيقية لأن مفاتيح Stripe الحقيقية مستبعدة، ويُستخدم `FakeExternalPaymentGateway`.
- اختبارات العقد تعمل دون مصادقة لأن المصادقة غير مفعّلة حاليًا في البيئة.
- خط CI لا يفترض منصة نشر محددة؛ يتم ربط أمر النشر عبر `DEPLOY_COMMAND`.
