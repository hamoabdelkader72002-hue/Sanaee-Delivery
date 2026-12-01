# المهام 11–14: المستندات، سجل الانضمام، العقوبات، وأرقام الهواتف

## 11. إعادة رفع مستند المزوّد

- أُضيف `ProviderDocument.ReUpload(url)` في `ProviderDocument.cs`.
- المستندات المسموح إعادة رفعها: `Pending` و`Rejected` و`ReUploadRequired` و`Expired`.
- المستند `Approved` لا يمكن للمزوّد تعديله؛ يتطلب تدخل الإدارة.
- بعد إعادة الرفع تعود الحالة إلى `Pending`، ثم تُشتق حالة طلب الانضمام من جديد عبر `ProviderApplicationWorkflowService.SyncStatusAsync`.
- نقطة النهاية الجديدة:

```http
PUT /api/ProviderDocuments/{providerId}/reupload/{documentId}
Content-Type: application/json

{
  "documentUrl": "https://example.com/corrected.pdf"
}
```

- أُضيف قيد فريد على `(ProviderId, Type)` في `ProviderDocuments`، مع تحويل تعارض القيد إلى `409 Conflict` بدل `500`.
- عند إرسال أكثر من مستند من نفس النوع في `CreateProvider` يتم رفض الطلب بـ `409`.

## 12. منع إنشاء سجل حالة انضمام يدويًا

- حُذف endpoint:

```http
POST /api/ApplicationHistories/{AdminId}
```

- حُذفت أوامر `CreateApplicationHistory` و`ApplicationHistoryDto` غير المستخدمة.
- بقي endpoint القراءة فقط:

```http
GET /api/ApplicationHistories/{ProviderId}
```

- سجلات الحالة تُنشأ الآن من `ProviderApplicationWorkflowService`:
  - `CreateInitialHistory` عند إنشاء المزوّد.
  - `SyncStatusAsync` بعد أي تغيير في المستندات.

## 13. عقوبة إلغاء المزوّد

- `ProviderPenaltyService` لم يعد فارغًا:
  - يسجّل `AuditLog` بنوع `EntityName.ProviderPenalty` وإجراء `ActionType.ProviderPenalized`.
  - يمنع تكرار العقوبة لنفس الطلب عند إعادة نشر حدث الـ Outbox.
- يمكن تفعيل خصم مالي اختياري من محفظة المزوّد عبر:

```json
"ProviderPenalties": {
  "CancellationFee": 0
}
```

- القيمة الافتراضية `0` تعني تسجيل العقوبة فقط دون حركة مالية.
- عند قيمة أكبر من صفر:
  - يُخصم المبلغ من محفظة المزوّد حتى لو أصبح الرصيد سالبًا.
  - تُسجّل `WalletTransaction` بنوع `TransactionType.ProviderPenalty`.
- لا يوجد تعليق تلقائي للحساب؛ لأن سياسة التعليق تحتاج حدودًا وقواعد واضحة من الإدارة.

## 14. توحيد أرقام الهواتف ومنع التكرار

- أُضيف `PhoneNumberNormalizer` لتوحيد الأرقام بصيغة E.164، مع `+20` كدولة افتراضية.
- أمثلة:

| الإدخال | المخزَّن |
|---|---|
| `01271161548` | `+201271161548` |
| `201271161548` | `+201271161548` |
| `00201271161548` | `+201271161548` |
| `+20 127 116 1548` | `+201271161548` |

- `CreateCustomer` و`CreateProvider` و`VerifyPhoneOtp` و`SendPhoneOtp` تستخدم نفس التوحيد.
- `CreateCustomer` و`CreateProvider` يفحصان الرقم قبل إنشاء الحساب ويعيدان `409 Conflict` برسالة عربية عند التكرار.
- أُضيف قيد فريد على `UserPhones.PhoneNumber`.
- Migration `20261106194529_AddProviderDocumentAndUserPhoneUniqueness`:
  - وحّدت الأرقام الحالية.
  - حذفت التكرارات مع تفضيل المستخدم النشط غير المحذوف.
  - أعادت تعيين `IsDefault` لمن فقد هاتفه الافتراضي.
  - نظّفت أي مستندات مزوّد مكررة قبل إنشاء القيد الفريد.
- تم تطبيق الـ Migration على قاعدة البيانات الحالية.

## التحقق

- `dotnet build "Sanaee Delivery.slnx"` → `0 Error(s)`.
- `dotnet test tests\Sanaee.Delivery.UnitTests\Sanaee.Delivery.UnitTests.csproj` → `58/58` ناجحة.
- تحذيرات `NU1902/NU1903` الخاصة بحزمة `System.Security.Cryptography.Pkcs` ما زالت موجودة ولا تمنع البناء.
