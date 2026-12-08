# المرحلة الثالثة – CS312 – Digital Library System

## التشغيل على Windows
1. فك ضغط الملف في مجلد جديد. لا تستبدل النسخة الأصلية قبل الاختبار.
2. ثبّت Visual Studio الداعم لـ .NET 10 مع Desktop Development with .NET وSQL Server Express LocalDB.
3. افتح DigitalLibrarySystem.sln، ثم Restore NuGet Packages ثم Build Solution.
4. اجعل LibraryManagementSystem هو Startup Project ثم F5. حساب التجربة admin / admin123 أو user / 123456. لا تستخدم حسابات التجربة في الإنتاج.
5. قاعدة البيانات الأصلية SQL Server LocalDB باقية كما هي. يمكن ضبط DLS_SQL_CONNECTION كما في README.
6. افتح تبويب Network & Background Tasks. ابدأ السيرفر على 8888. اضغط Connect ثم Send لأمر SEARCH Clean Code.
7. افتح نسخة ثانية من التطبيق عبر تشغيل exe من bin/Debug/net10.0-windows أو Start Without Debugging من جلسة Visual Studio ثانية. سجّل الدخول واتصل بنفس العنوان والمنفذ دون تشغيل سيرفر ثانٍ. يجب ظهور Clients: 2 في النسخة الأولى.

## سيناريو المناقشة (اختبره قبل التسليم)
- Start Server ثم Connect من نسختين؛ تحقق من رسالة الترحيب والعداد.
- أرسل PING وHELP وSEARCH Clean Code وCHECK 978-0132350884 وSTATS من العميلين. أرسل أوامر متعددة دون إعادة الاتصال.
- اكتب إعلاناً في خانة Library announcement واضغط Broadcast. تحقق من NOTICE في نافذتي العملاء.
- افصل العميل الثاني وتحقق من استمرار عمل الأول. اتصل مجدداً ثم أوقف السيرفر وتحقق من حالة الاتصال في العميلين.
- جرّب الاتصال والسيرفر متوقف، ثم تشغيله وإعادة الاتصال. جرّب تشغيل سيرفر آخر على نفس المنفذ (خطأ متوقع).
- Run Inventory Audit: حرّك النافذة وغيّر التبويب أثناء التقدم، ثم Cancel Audit. أعد التشغيل حتى 100% وتحقق من نتيجة الجرد الحقيقية. توجد مهلة صغيرة لكل كتاب لإظهار الإلغاء في بيانات العرض الصغيرة؛ ليست جزءاً من الحساب.
- اختبر تسجيل الدخول، إضافة وتعديل وحذف كتاب تجريبي، أعضاء، استعارة وإرجاع، التقارير والحفظ، ثم أعد تشغيل التطبيق للتحقق من استمرار البيانات.
- Test > Run All Tests؛ أضيفت اختبارات اتصالات فعلية واختبارات الجرد. تتطلب اختبارات قاعدة البيانات LocalDB.

## أسئلة المناقشة وإجاباتها
1. ما UI Thread؟ المسار المسؤول عن معالجة أحداث ورسم Windows Forms. العمليات الطويلة عليه تجمد الواجهة.
2. ما Multithreading؟ تشغيل مسارات عمل متعددة داخل العملية. السيرفر يستخدم Task.Run لمعالجة العملاء بشكل مستقل والجرد يستخدم Task.Run لمعالجة بيانات الكتب.
3. الفرق بين async وTask.Run؟ async/await يسمح بالانتظار دون حجب مسار الواجهة، ولا ينشئ مساراً جديداً بالضرورة. Task.Run يجدول العمل على ThreadPool.
4. لماذا لا نستخدم Thread.Sleep على UI؟ يحجب معالجة الأحداث. Task.Delay قابل للانتظار والإلغاء دون حجب المسار.
5. Progress Reporting؟ Progress<int> ينقل نسبة الكتب المعالجة إلى سياق واجهة Windows Forms.
6. CancellationTokenSource؟ يرسل إشارة إلغاء تعاونية، ويستخدم ThrowIfCancellationRequested وTask.Delay(token). تحميل الكتب الأولي من قاعدة البيانات لا يمرر token حالياً؛ الإلغاء يستجيب عند انتهاء الاستعلام.
7. ما Race Condition؟ نتيجة تعتمد على ترتيب غير مضمون لوصول عدة مهام إلى البيانات المشتركة.
8. أين Synchronization؟ lock(_gate) يحمي جلسة السيرفر ومجموعة العملاء؛ SemaphoreSlim يحمي كتابة الرسائل على StreamWriter لكل اتصال. لا نضع await داخل lock.
9. كيف يحدث Thread-Safe UI؟ OnPhase3UI يستخدم InvokeRequired وBeginInvoke؛ Progress<int> أُنشئ على UI thread.
10. ما TCP؟ بروتوكول اتصال يوفر تدفق bytes مرتباً وموثوقاً. لا يحفظ حدود الرسائل، لذلك نستخدم أسطراً مفصولة بنهاية السطر.
11. الفرق بين TcpListener وTcpClient؟ الأول ينتظر الاتصالات والثاني يمثل الطرف المتصل، وNetworkStream للقراءة والكتابة.
12. كيف يدعم السيرفر عميلين؟ AcceptTcpClientAsync داخل حلقة، وTask مستقلة لكل اتصال.
13. كيف يستمر الاتصال؟ ReadLineAsync في حلقة على الطرفين، ولا يغلق بعد كل أمر. QUIT أو Disconnect أو Stop ينهي الاتصال.
14. لماذا UTF-8؟ لتحويل النص إلى bytes بشكل يدعم العربية والإنجليزية.
15. ما الفرق بين localhost وIPAddress.Any؟ الأول للتجربة على نفس الجهاز فقط؛ Any يستمع على كل واجهات IPv4. اخترنا Loopback حتى لا نعرض بيانات المكتبة لشبكة خارجية بلا مصادقة.
16. كيف تعالج الأخطاء؟ try/catch وإلغاء العمليات وإغلاق TcpClient وإزالة العميل من المجموعة وتحديث الحالة.
17. كيف ترتبط الشبكة بالمشروع؟ SEARCH وCHECK وSTATS تستخدم خدمات المكتبة الأصلية وقاعدة بيانات SQL Server؛ ليست مجرد Chat منفصل.
18. ما Broadcast؟ إرسال إشعار غير مطلوب مسبقاً لكل اتصال مسجل، مع كتابة متزامنة آمنة لكل عميل.
19. ما الفرق بين TCP وUDP؟ TCP اتصال وتدفق مرتب موثوق، UDP datagrams دون ضمان تسليم أو ترتيب مدمج.
20. ماذا يحدث عند انقطاع الاتصال؟ انتهاء القراءة أو استثناء يؤدي لتنظيف الاتصال وتحديث الواجهة؛ يمكن إعادة الاتصال يدوياً.

## خريطة الكود
- GUI/MainForm.Phase3.cs: التبويب، الأحداث، تحديث GUI، دورة حياة الاتصال والجرد.
- Network/LibraryNetworkServer.cs: جلسة الاستماع، العملاء، الأوامر، Broadcast، lock.
- Network/PersistentLibraryClient.cs: ConnectAsync، ReceiveAsync، SendAsync، Disconnect بواسطة Dispose.
- Services/InventoryAudit.cs: جرد بيانات حقيقية، Task.Run، IProgress، CancellationToken.
- tests/.../NetworkProtocolTests.cs وInventoryAuditTests.cs: حالات اختبار جديدة.

## حدود النسخة
لم يتم تنفيذ Build أو اختبارات Windows/SQL Server في بيئة إعداد الحزمة لعدم توفر .NET SDK وWindows. اختبار جهاز Windows إلزامي قبل التسليم. الاتصال المحلي فقط؛ لا مصادقة مستقلة على TCP، لذلك لا يُعرض على الإنترنت. أمر OVERDUE متاح محلياً عبر الواجهة ولا يعرض أسماء المستعيرين عبر TCP. الجرد إضافة جديدة لا يستبدل التقارير السابقة. لا يوجد رفع GitHub تلقائي؛ ارفع الملفات بعد الاختبار وسلّم الرابط فردياً.
