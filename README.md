# Team Task API

Intellium backend staj vaka çalışması için geliştirilen, ekiplerin görevlerini ve alt görevlerini takip edebildiği bir REST API. C#, ASP.NET Core (.NET 10), PostgreSQL ve Entity Framework Core kullanır.

Bu çalışma benim ilk .NET Web API deneyimimdir. Daha önce Node.js, Express ve PostgreSQL ile çalıştım. Geliştirme sırasında yapay zekâ desteğinden faydalandım.

## Kurulum

Gereksinimler: .NET 10 SDK, çalışan bir PostgreSQL sunucusu ve Git. Otomatik HTTP testleri için Python 3 gerekir; ek Python paketi gerekmez.

```bash
dotnet restore
dotnet tool restore
```

PostgreSQL'de `team_task_db` isimli boş bir veritabanı oluşturun. Bağlantı bilgisini kendi yerel ortamınıza göre ayarlayın (örnekteki şifre yer tutucudur):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=team_task_db;Username=postgres;Password=YOUR_PASSWORD"
dotnet ef database update
dotnet run
```

Uygulama başlangıcında da bekleyen migration'lar uygulanır ve ilk migration dört kullanıcıyı ekler. Gerçek şifre depoda tutulmaz. Development dışındaki ortamlarda bağlantı bilgisi `ConnectionStrings__DefaultConnection` ortam değişkeni ile verilebilir.

API varsayılan olarak `http://localhost:5257` adresinde çalışır. Swagger arayüzü `/swagger` adresindedir. Hazır header ve body örnekleri için `TeamTaskApi.http` kullanılabilir.

## Kullanıcılar

| ID | Ad | Rol |
|---|---|---|
| 1 | Ayşe | Admin |
| 2 | Mehmet | Member |
| 3 | Zeynep | Member |
| 4 | Can | Member |

Her API isteğinde `X-User-Id` header'ı gönderilir. Örnek: `X-User-Id: 2` isteğin Mehmet tarafından yapıldığını belirtir. Eksik veya bilinmeyen ID için 401 dönülür. Bu, vaka çalışması için basit kullanıcı belirleme mekanizmasıdır ve gerçek kimlik doğrulama sağlamaz.

## Endpointler

| Method | URL | Açıklama |
|---|---|---|
| GET | `/api/users` | Kullanıcılar |
| POST | `/api/tasks` | Görev oluşturma (201) |
| GET | `/api/tasks` | Sayfalı görev listesi |
| GET | `/api/tasks/{id}` | Görev detayı |
| PUT | `/api/tasks/{id}` | Görev bilgilerini güncelleme |
| DELETE | `/api/tasks/{id}` | Görev silme (204) |
| POST | `/api/tasks/{id}/subtasks` | Alt görev ekleme (201) |
| GET | `/api/tasks/{id}/subtasks` | Alt görevler |
| PATCH | `/api/tasks/{id}/subtasks/{subtaskId}/complete` | Alt görevi tamamlama |
| PATCH | `/api/tasks/{id}/status` | Durumu ilerletme |
| GET | `/api/tasks/{id}/history` | Durum değişiklik geçmişi |
| GET | `/api/reports/workload` | Kullanıcı iş yükü raporu |

Örnek görev oluşturma (POST `/api/tasks`, header `X-User-Id: 1`):

```json
{
  "title": "Create registration API",
  "assigneeId": 2,
  "priority": "High",
  "dueDate": "2027-01-15T18:00:00Z"
}
```

Öncelikler `Low`, `Medium`, `High`. Yeni görev her zaman `To Do` durumunda başlar. Tarihler UTC olarak saklanır. Güncelleme aynı alanları alır; durum ayrı endpoint ile değiştirilir.

Liste örneği: `GET /api/tasks?assigneeId=2&status=To%20Do&page=1&pageSize=10`. Varsayılan sayfa 1 ve sayfa boyutu 10, en fazla 100 kayıt. Yanıtta `page`, `pageSize`, `totalCount` ve `items` bulunur.

Durum değiştirme isteği: `PATCH /api/tasks/1/status`, body `{"status":"In Progress"}`. Görevin atandığı kullanıcı veya Admin bunu yapabilir. Sıra `To Do → In Progress → Done`, geri dönüş veya adım atlama yoktur. Tamamlanmamış alt görev varsa Done reddedilir. Kullanıcı başına üç aktif görev sınırı hem durum değişiminde hem aktif görev yeniden atandığında kontrol edilir. Geçerli durum değişimleri geçmişe yazılır.

Hatalarda JSON `{"message":"..."}` ve uygun HTTP kodu (400 geçersiz istek, 401 kullanıcı eksik/geçersiz, 403 yetkisiz işlem, 404 kayıt yok, 409 iş kuralı ihlali) kullanılır.

## İş yükü raporu

`GET /api/reports/workload` her kullanıcı için açık görev sayısı (`openTaskCount`), geciken görev sayısı (`overdueTaskCount`) ve son 30 günde tamamlanan görevlerin ilerlemeden tamamlanmaya kadar ortalama süresini dakika (`averageCompletionMinutes`) döndürür. Tamamlanmış görev yoksa ortalama `null` olur. Görevi olmayan kullanıcılar listelenir.

## Otomatik testler

Testleri **boş ve ayrı bir test veritabanında** çalıştırın. Örneğin ayrı bir `team_task_test` veritabanı oluşturup API'yi bu bağlantıyla başlatın (test bitince normal bağlantıyı geri ayarlayın). Testler oluşturduğu görevleri siler.

API çalışırken ikinci terminalde:

```bash
python tests/test_api.py
```

Testler gerçek HTTP istekleri gönderir. Kimlik kontrolü, geçiş sırası, rol kontrolü, alt görev engeli, aktif görev sınırı, yeniden atama, durum geçmişi, filtreleme ve rapor kontrol edilir. Farklı port için `TEAM_TASK_API_URL` ortam değişkeni kullanılabilir.

## Performans ölçümü

API'yi durdurup şu komutu çalıştırın:

```bash
dotnet run -- --benchmark
```

Komut 10.000 örnek görev ve ilgili durum geçmişlerini bir transaction içinde ekler. Isınma sorgusundan sonra raporu beş kez çalıştırıp her ölçümü ve ortalamayı milisaniye olarak ekrana yazdırır. Sonunda transaction geri alınır, örnek satırlar kalıcı olarak eklenmez. PostgreSQL sıra numaraları ilerleyebilir. Ölçüm ayrıntıları `KARARLAR.md` dosyasındadır.

## Doğrulama durumu

İlk CRUD, kullanıcı kontrolü, filtreleme ve alt görevler geliştirme sırasında Postman ile denendi. Son eklenen durum kuralları, rapor, migration ve otomatik testler kod düzeyinde hazırlandı; bunların gerçek PostgreSQL üzerinde çalıştırılması ve performans ölçümü henüz doğrulanmadı. `dotnet build`, yukarıdaki otomatik test komutu ve benchmark ile son doğrulama yapılmalıdır. Eş zamanlı istek senaryosu için yaklaşım `KARARLAR.md` dosyasında açıklanmıştır.
