# Teknik kararlar

## 1. Controller, Service ve Entity Framework Core

**Karar:** Controller HTTP isteğini ve yanıtı yönetiyor, `TaskService` görev işlemlerini ve beş iş kuralını uyguluyor. `AppDbContext` doğrudan serviste kullanılıyor.

**Neden:** Aynı durum kuralının farklı endpointlerde tekrar edilmesini önlüyor. Dört tabloluk bu projede ayrı bir repository katmanı eklemeye ihtiyaç yok.

**Alternatif:** Minimal API veya ayrı repository katmanı.

**Bedel:** Service, EF Core'a doğrudan bağımlı; farklı veri erişim teknolojisine geçmek için servis değişmeli.

## 2. HTTP header ile kullanıcı belirleme

**Karar:** `CurrentUserMiddleware`, `/api` isteklerinden `X-User-Id` değerini alır, kullanıcıyı PostgreSQL'de doğrular ve `HttpContext.Items` içine koyar. Durum değiştirme yetkisi serviste kontrol edilir.

**Neden:** Vaka JWT ya da login istemiyor ve dört sabit kullanıcının kolay denenmesini istiyor. Bu yöntemle Postman'da header'ı değiştirerek farklı roller test edilebilir.

**Alternatif:** JWT, session ve parola doğrulaması.

**Bedel:** Header'daki ID taklit edilebilir. Gerçek kullanıcı doğrulaması için uygun değildir; bu mekanizma yalnızca vaka kapsamındadır.

## 3. Ayrı durum geçişi ve ilişkisel veri modeli

**Karar:** Users, Tasks, Subtasks ve StatusHistories tablolarını birbirine foreign key ile bağladım. Görev güncelleme DTO'su status kabul etmiyor; `/status` endpoint'i gerekli kontrolleri uyguluyor. Geçmiş ve yeni durum aynı `SaveChangesAsync` çağrısında kaydediliyor.

**Neden:** Genel güncelleme yoluyla geçiş kurallarının atlanması önleniyor. Geçmişten tamamlama süresi hesaplanabiliyor. Tamamlanmış göreve yeni tamamlanmamış alt görev eklenmiyor.

**Alternatif:** Tek update endpoint'inde tüm alanları yönetmek veya ayrı tarih sütunlarıyla süreyi tutmak.

**Bedel:** Geçiş geçmişinin ayrı tablo olarak saklanması ek kayıt ve sorgu gerektiriyor. Görev silinince ilgili alt görevler ve geçmiş cascade ile silinir, rapor kalan görevlerden hesaplanır. Tamamlanmış görev başka kişiye atanırsa rapor mevcut atanan kişiye göre hesaplanır. Öncelik için Low/Medium/High kullanılır.

## 4. İş yükü raporu ve performans

**Karar:** Raporu `ReportService` içinde tek parametreli SQL sorgusuyla hesaplıyorum. Görevler ve geçmiş ayrı CTE'lerde gruplanır, ardından Users ile LEFT JOIN yapılır. Gecikme ve 30 günlük pencere UTC üzerinden hesaplanır. Ortalama dakika cinsindedir.

**Neden:** Her kullanıcıya ayrı sorgu gönderilmez ve 10.000 satır uygulama belleğine yüklenmez. `Tasks(AssigneeId, Status)` indeksi aktif görev kontrolü ve atanan kişi/durum filtrelerini, `StatusHistories(NewStatus, ChangedAt, TeamTaskId)` indeksi ise yakın zamanda tamamlanan geçmiş kayıtlarının seçimini destekler. Mevcut `StatusHistories(TeamTaskId)` indeksi görev geçmişi birleşiminde kullanılır. Tüm görevlerin sayıldığı raporda PostgreSQL tam tablo taramasını daha ucuz bulabilir.

**Alternatif:** LINQ ile aynı toplulaştırma veya önceden hesaplanan rapor tablosu.

**Bedel:** SQL, PostgreSQL'e özel FILTER ve EXTRACT kullanır. İndeksler yazma sırasında ek maliyet yaratır. Sorgu planı veri dağılımına bağlıdır.

**Ölçüm:** `dotnet run -- --benchmark` komutu 10.000 görev ve geçmiş kayıtlarını geçici transaction içinde oluşturur, bir ısınma ve beş zamanlı sorgu çalıştırır. Sonuçta ortalama süre yazdırılır. Bu sürüm hazırlanırken PostgreSQL/.NET çalıştırma ortamı bulunmadığından gerçek milisaniye değeri henüz ölçülmemiştir; ölçülmemiş sonuç vermiyorum.

## 5. Otomatik HTTP testleri

**Karar:** Python standart kütüphanesiyle gerçek API üzerine otomatik testler yazıldı. Test veritabanının ayrı ve boş olması beklenir.

**Neden:** Ek test kütüphanesi gerektirmeden middleware, controller, service ve PostgreSQL akışı birlikte sınanır. Başarılı istek kadar hata durumları da kontrol edilir.

**Alternatif:** xUnit ile ayrı .NET test projesi ve WebApplicationFactory.

**Bedel:** API'nin çalışır olması ve Python kurulumu gerekir. Testler gerçek veritabanı kullandığı için izole test veritabanı gerekir.

## Eş zamanlı istek sorusu

1. Mehmet'in iki aktif görevi varken A ve B için iki istek aynı anda gelirse, mevcut kodda iki istek de `CountAsync` sonucunu 2 görebilir. Okuma ve yazma tek bir ortak kilit altında olmadığı için ikisi de başarılı olabilir ve sınır dörde çıkabilir. Aynı risk aktif görevin yeniden atanmasında da vardır. `SaveChangesAsync` durum ile geçmişi birlikte kaydeder ama önceki sayım sorgusunu diğer isteklerden izole etmez.
2. Bunu PostgreSQL'de Serializable transaction ile çözebilirim. Sayım ve güncelleme aynı transaction içinde yapılır. PostgreSQL çakışan transaction'lardan birini serialization hatasıyla iptal eder; istek yeniden denenip sayı tekrar kontrol edilir veya 409 dönülür. Hem durum değiştirme hem yeniden atamada bu yaklaşım gerekir. Alternatif olarak ilgili kullanıcı satırı `SELECT ... FOR UPDATE` ile kilitlenebilir; birden fazla kullanıcı kilitlendiğinde ID sırası izlenerek deadlock riski azaltılır. Bu vaka kapsamında eş zamanlı çözüm yazılı olarak açıklanmıştır, kodda uygulanmamıştır.
