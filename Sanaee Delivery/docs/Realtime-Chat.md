# المحادثة اللحظية (SignalR)

هذا المستند يوضح طريقة عمل محادثة الطلب بين العميل والفني بعد قبول العرض.

## 1. الـ Hub

- الرابط: `/hubs/chat`
- كل طلب له مجموعة مستقلة باسم `Order_{orderId}`.
- لا تُبث الرسائل إلى كل العملاء، بل إلى مجموعة الطلب فقط.

## 2. الانضمام والانصراف

بعد الاتصال بالـ Hub يستدعي العميل إحدى الطريقتين:

```js
await connection.invoke("JoinOrder", orderId, userId);
// أو
await connection.invoke("JoinOrderGroup", orderId, userId);
```

وعند مغادرة الشاشة:

```js
await connection.invoke("LeaveOrder", orderId);
// أو
await connection.invoke("LeaveOrderGroup", orderId);
```

يتم التحقق من أن `userId` هو العميل صاحب الطلب أو الفني المقبول في العرض. وإذا لم يكن أحدهما يُرفض الانضمام.

> عند قطع اتصال SignalR تتم إزالة الاتصال من كل المجموعات تلقائيًا، لذلك لا حاجة لاستدعاء `LeaveOrder` عند إغلاق التطبيق.

## 3. استقبال الرسائل

عند حفظ رسالة جديدة يتم بث الحدث التالي إلى مجموعة الطلب:

```text
ReceiveMessage
```

شكل البيانات:

```json
{
  "messageId": 100,
  "messageKey": "8c7f0d9e-2b1a-4f6c-9d3e-1a2b3c4d5e6f",
  "content": "الرسالة",
  "type": "Text",
  "attachmentUrl": null,
  "sentAt": "2026-11-03T10:00:00Z",
  "isSystemMessage": false,
  "senderId": 2,
  "firstName": "أحمد",
  "lastName": "محمد",
  "orderId": 15
}
```

- `messageKey`: مفتاح ثابت من نوع GUID يتم إنشاؤه قبل الحفظ. استخدمه في الواجهة لربط الرسالة فور وصولها، حتى قبل معرفة رقم قاعدة البيانات.
- `messageId`: رقم الرسالة في قاعدة البيانات. يظهر بعد نجاح الحفظ، وقد يكون `null` في أحداث Outbox القديمة جدًا التي لا تحتوي على `messageKey`.

### إنشاء رسالة

كل مسارات إنشاء الرسائل (`text` و`media` و`voice` و`location`) ترجع الآن `messageKey` مع `id`:

```json
{
  "id": 100,
  "messageKey": "8c7f0d9e-2b1a-4f6c-9d3e-1a2b3c4d5e6f",
  "message": "Message Created Successfully!"
}
```

هذا يسمح للمرسل بربط رسالته فورًا حتى لو لم يصل حدث SignalR.

## 4. قراءة الرسائل

### جلب الرسائل

```http
GET /api/Messages?OrderId=15&PageNumber=1&PageSize=50
```

النتيجة أصبحت مقسمة إلى صفحات:

```json
{
  "items": [
    {
      "messageId": 100,
      "messageKey": "8c7f0d9e-2b1a-4f6c-9d3e-1a2b3c4d5e6f",
      "orderId": 15,
      "content": "الرسالة",
      "type": "Text",
      "attachmentUrl": null,
      "sentAt": "2026-11-03T10:00:00Z",
      "readAt": null,
      "durationInSeconds": null,
      "isSystemMessage": false,
      "senderId": 2,
      "recipientId": 3
    }
  ],
  "pageNumber": 1,
  "pageSize": 50,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

الترتيب ثابت: `sentAt` أولًا، ثم `id` عند تساوي الوقت. هذا يمنع تكرار أو فقدان الرسائل بين الصفحات.

- `pageNumber` يبدأ من `1`.
- `pageSize` من `1` إلى `100`، والافتراضي `50`.

### تعليم الرسائل كمقروءة

```http
PATCH /api/Messages
Content-Type: application/json
```

```json
{
  "senderId": 2,
  "orderId": 15
}
```

`senderId` هو الطرف الذي أرسل الرسائل المراد تعليمها كمقروءة، وليس المستخدم الذي يقرأ الآن.

بعد نجاح الحفظ يتم بث الحدث التالي إلى مجموعة الطلب:

```text
MessagesRead
```

شكل البيانات:

```json
{
  "orderId": 15,
  "senderId": 2,
  "messageIds": [100, 101],
  "messageKeys": [
    "8c7f0d9e-2b1a-4f6c-9d3e-1a2b3c4d5e6f",
    "1f2e3d4c-5b6a-7980-1234-56789abcdef0"
  ],
  "readAt": "2026-11-03T10:05:00Z"
}
```

`senderId` هو صاحب الرسائل التي تم تعليمها كمقروءة. استخدم `messageKeys` لتحديث الرسائل التي وصلت لحظيًا، أو `messageIds` للرسائل التي تم تحميلها من قاعدة البيانات. ويمكن أيضًا استخدام `senderId` مع `readAt` كحل احتياطي.

كل الرسائل التي تم تعليمها في الطلب الواحد تأخذ نفس قيمة `readAt` حتى تظهر كعلامة قراءة واحدة.

إذا فشل بث `MessagesRead` بعد حفظ حالة القراءة في قاعدة البيانات، لا يُفشل طلب HTTP؛ يتم تسجيل تحذير فقط، لأن البيانات محفوظة بالفعل.

## 5. أمثلة عميل JavaScript

```js
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/hubs/chat")
  .withAutomaticReconnect()
  .build();

connection.on("ReceiveMessage", (message) => {
  console.log("رسالة جديدة", message.messageId, message.messageKey);
});

connection.on("MessagesRead", (payload) => {
  console.log(
    "تم قراءة الرسائل",
    payload.messageIds,
    payload.messageKeys,
    payload.readAt
  );
});

await connection.start();
await connection.invoke("JoinOrder", orderId, userId);
```

## 6. ملاحظات تنفيذية

- معالج `MessageSentSignalRHandler` موجود في مشروع API، وتم تسجيل Handlers من تجميعة API في `Program.cs`.
- بث حالة القراءة يتم عبر `IChatBroadcaster`، وتنفيذه `SignalRChatBroadcaster` في مشروع API.
- `MessageId` تمت إضافته إلى `GetMessageDto` مع Mapping من `Message.Id`.
- `MessageKey` مفتاح ثابت من نوع GUID يُنشأ داخل الكيان قبل الحفظ، وله فهرس فريد في قاعدة البيانات.
- Migration `AddMessageKey` تضيف العمود وتُعبّئ الرسائل القديمة بـ `NEWID()` قبل إنشاء الفهرس الفريد، لذلك لا توجد مفاتيح فارغة أو مكررة.
- عند تفعيل المصادقة يجب أخذ `userId` من هوية المستخدم الموثقة بدل تمريره من العميل.
