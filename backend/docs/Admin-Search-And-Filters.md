# البحث والفلاتر في الإدارة

هذا المستند يوضح معاملات البحث والفلاتر المدعومة في قوائم الإدارة. جميع المعاملات اختيارية، وجميع التواريخ تُرسل بصيغة `yyyy-MM-dd` أو ISO 8601، ويُضمّن `toDate` اليوم كاملًا.

## 1. قائمة المزوّدين

```http
GET /api/Providers?searchTerm=أحمد&categoryId=3&isActive=true&fromDate=2026-01-01&toDate=2026-01-31&pageNumber=1&pageSize=10
```

| المعامل | النوع | الوصف |
|---|---|---|
| `searchTerm` | string | البحث في الاسم الأول، الاسم الأخير، الاسم الكامل، البريد، الهاتف، والرقم القومي. |
| `categoryId` | int | فلترة المزوّدين المرتبطين بتصنيف معين. |
| `isActive` | bool | فلترة حسب حالة الحساب: `true` نشط، `false` موقوف. |
| `fromDate` | date | بداية تاريخ إنشاء الحساب. |
| `toDate` | date | نهاية تاريخ إنشاء الحساب، مع تضمين اليوم كاملًا. |
| `pageNumber` | int | رقم الصفحة، يبدأ من 1. |
| `pageSize` | int | حجم الصفحة، من 1 إلى 100. |

النتيجة تحتوي الآن على `phoneNumber` و`createdAt` بجانب بيانات المزوّد والتصنيفات.

## 2. قائمة الطلبات للإدارة

```http
GET /api/Orders/admin?searchTerm=100&status=Completed&categoryId=3&fromDate=2026-01-01&toDate=2026-01-31&pageNumber=1&pageSize=10
```

| المعامل | النوع | الوصف |
|---|---|---|
| `searchTerm` | string | البحث في رقم الطلب، اسم العميل، هاتف العميل، بريد العميل، اسم المزوّد، التصنيف، ووصف المشكلة. |
| `status` | enum | حالة الطلب: `Pending` أو `OfferAccepted` أو `InProgress` أو `Completed` أو `Cancelled`. |
| `categoryId` | int | فلترة حسب التصنيف. |
| `fromDate` | date | بداية تاريخ إنشاء الطلب. |
| `toDate` | date | نهاية تاريخ إنشاء الطلب، مع تضمين اليوم كاملًا. |
| `pageNumber` | int | رقم الصفحة. |
| `pageSize` | int | حجم الصفحة، من 1 إلى 100. |

## 3. طلبات عميل واحد

```http
GET /api/Orders/customer/15?searchTerm=سباكة&status=Completed&categoryId=3&fromDate=2026-01-01&toDate=2026-01-31
```

| المعامل | النوع | الوصف |
|---|---|---|
| `searchTerm` | string | البحث في رقم الطلب، التصنيف، وصف المشكلة، واسم المزوّد. |
| `status` | enum | حالة محددة. عند إرسالها تُعرض هذه الحالة حتى لو كانت `Completed` أو `Cancelled`. |
| `categoryId` | int | فلترة حسب التصنيف. |
| `fromDate` | date | بداية تاريخ الإنشاء. |
| `toDate` | date | نهاية تاريخ الإنشاء، مع تضمين اليوم كاملًا. |

بدون `status` تُستبعد الطلبات `Completed` و`Cancelled` تلقائيًا، ويُعرض فقط الطلبات النشطة. لإظهار السجل الكامل أرسل الحالة المطلوبة صراحةً.

## 4. أمثلة استجابة

قائمة المزوّدين والطلبات للإدارة تُرجع `PagedResult`:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 0,
  "totalPages": 0,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

طلبات العميل تُرجع مصفوفة مباشرة من الطلبات المطابقة.

## 5. ملاحظات

- `searchTerm` يُقصّ من المسافات، والحد الأقصى 200 حرف.
- `categoryId` يجب أن يكون أكبر من صفر.
- `fromDate` يجب أن يكون قبل أو يساوي `toDate`.
- البحث غير حساس لحالة الأحرف حسب Collation قاعدة البيانات.
- البحث برقم الطلب يطابق الرقم الصحيح، وليس مجرد احتواء نصي داخل أرقام أخرى.
