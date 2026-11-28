# YMH219-ChatApp — İstemci-Sunucu Masaüstü Sohbet Uygulaması

**Nesne Tabanlı Programlama (YMH 219)** dersi 5. Uygulama Ödevi kapsamında C#, .NET ve Windows Forms kullanılarak geliştirilmiş; **TCP/IP (`TcpListener` / `TcpClient`)**, asenkron ağ programlama (`async`/`await`), çoklu sohbet odası, özel mesajlaşma (DM) ve sohbet geçmişi dışa aktarım özelliklerine sahip modern koyu temalı masaüstü sohbet uygulamasıdır.

---

## Canlı Ekran Kaydı (Demo)

![YMH219 ChatApp Canlı Demo](docs/screenshots/demo.gif)

---

## Ekran Görüntüleri

### 1. Başlatıcı Ekranı (Sunucu, İstemci ve Tek Tıkla Hızlı Demo)
![Başlatıcı Ekranı](docs/screenshots/01-launcher.png)

### 2. TCP Sunucu Yönetim Paneli (Canlı İstemci Listesi ve Olay Günlüğü)
![TCP Sunucu Paneli](docs/screenshots/02-server-panel.png)

### 3. Sohbet İstemcisi (Çoklu Oda, Zaman Damgalı Baloncuklar ve Özel Mesaj)
![Sohbet İstemcisi](docs/screenshots/03-client-chat.png)

---

## Kullanılan Teknolojiler ve Paketler

| Bileşen | Teknoloji / Kütüphane |
| :--- | :--- |
| **Dil & Platform** | C# · .NET 10 (`net10.0-windows`) |
| **Masaüstü Arayüzü** | Windows Forms (Özel GDI+ koyu tema ve yuvarlatılmış bileşenler) |
| **Ağ İletişimi** | `System.Net.Sockets` (`TcpListener`, `TcpClient`, `NetworkStream`) |
| **Veri Akışı ve Protokol** | `StreamReader` / `StreamWriter` + `System.Text.Json` (Satır sonlu NDJSON protokolü) |
| **Eş Zamanlılık** | `async`/`await`, `CancellationToken`, `ConcurrentDictionary`, `SemaphoreSlim` |
| **Harici NuGet Paketleri** | Yok — Proje tamamen standart .NET kütüphaneleriyle harici bağımlılık gerektirmeden derlenir. |

---

## Uygulamanın Temel Özellikleri

### Asgari Gereksinimler
- **Yerel ve Yerel Ağ (LAN) Desteği:** Aynı bilgisayarda (`127.0.0.1`) veya aynı yerel ağdaki (LAN IP) cihazlar arasında TCP/IP üzerinden çalışır.
- **Kullanıcı Adı ile Bağlanma:** Boş, geçersiz karakterli veya sunucuda aktif olarak kullanılan (çakışan) kullanıcı adları sunucu tarafından doğrulanır ve reddedilir.
- **Zaman Damgalı Mesajlar:** Gönderilen ve alınan tüm oda mesajları, özel mesajlar ve sistem bildirimleri `HH:mm:ss` zaman bilgisiyle gösterilir.
- **Bağlan, Mesaj Gönder ve Bağlantıyı Kes:** Bağlantı durumu üst çubuktaki renkli durum rozeti (`Bağlı` / `Bağlanıyor...` / `Bağlı Değil`) ile anlık izlenir.
- **Çökmesiz Hata Yönetimi:** Sunucu kapalıyken bağlanma denemesi, ağ kopması, geçersiz port veya çakışan kullanıcı adı gibi hatalar uygulamanın kapanmasına yol açmadan bildirim çubuğu ile kullanıcıya aktarılır.
- **Sunucu İstemci Listesi ve Günlük:** Sunucu panelinde bağlı tüm istemcilerin kullanıcı adı, IP adresi, port numarası, aktif odası, bağlantı zamanı ve mesaj sayısı canlı listelenir; istenen istemcinin bağlantısı sunucudan kesilebilir.

### İsteğe Bağlı Geliştirmeler
- **Çoklu Sohbet Odaları:** Varsayılan `#Genel`, `#Yazılım`, `#Proje` odalarına ek olarak çalışma zamanında yeni sohbet odaları oluşturulabilir ve odalar arasında anlık geçiş yapılabilir.
- **Özel Mesaj (DM / Whisper):** Kullanıcı listesinden bir kişiye tıklayarak, alıcı seçiciden hedef belirleyerek veya sohbet kutusuna `@kullanici mesaj` / `/w kullanici mesaj` yazarak yalnızca ilgili kullanıcıya mor vurgulu özel mesaj gönderilebilir.
- **Mesaj Geçmişini ve Sunucu Günlüğünü Dosyaya Kaydetme:** Hem istemci sohbet geçmişi hem de sunucu olay günlüğü tarih-saat damgalı UTF-8 `.txt` dosyası olarak dışa aktarılabilir.

---

## Kapsam ve Güvenlik Sınırı

- Uygulama yalnızca ders kapsamında yerel bilgisayar (`127.0.0.1`) ve yerel ağ (LAN) içi eğitim amaçlı sohbet iletişimi için tasarlanmıştır.
- Arka planda gizli çalışma, başlangıçta otomatik çalışma, sistem dışı veri toplama veya harici sunuculara veri aktarımı kesinlikle yapılmaz.
- Ağ protokolünde maksimum paket boyutu (`32 KB`) ve mesaj uzunluğu (`2000` karakter) sınırı uygulanır.
- Gizlilik farkındalığı gereği özel mesajların (DM) içeriği sunucu olay günlüğüne yazılmaz; yalnızca yönlendirme bilgisi (`Gönderen -> Alıcı`) kaydedilir.

---

## Mimari ve Nesne Tabanlı Tasarım (OOP)

```text
YMH219-ChatApp/
├── YMH219-ChatApp.sln
├── .gitignore
├── README.md
├── docs/
│   └── screenshots/
│       ├── 01-launcher.png
│       ├── 02-server-panel.png
│       ├── 03-client-chat.png
│       └── demo.gif
└── src/
    └── YMH219.ChatApp/
        ├── Models/
        │   ├── MessageType.cs          # Protokol mesaj türleri ve günlük seviyeleri
        │   ├── ChatMessage.cs          # Mesaj domain modeli ve fabrika metotları
        │   ├── ClientInfo.cs           # Bağlı istemci meta verileri
        │   └── ServerLogEntry.cs       # Zaman damgalı sunucu günlük kaydı
        ├── Network/
        │   ├── ChatProtocol.cs         # NDJSON serileştirme, doğrulama ve LAN IP yardımcısı
        │   ├── ChatServer.cs           # Çoklu istemcili asenkron TCP sunucu motoru
        │   └── ChatClient.cs           # Asenkron TCP istemci motoru ve olay yönetimi
        ├── Services/
        │   └── ChatHistoryExporter.cs  # Sohbet ve sunucu günlüğü .txt dışa aktarım servisi
        ├── UI/
        │   ├── Theme/
        │   │   └── AppTheme.cs         # Koyu tema renk paleti, tipografi ve GDI+ yardımcıları
        │   ├── Controls/
        │   │   ├── ModernButton.cs     # Yuvarlatılmış, hover/press geçişli buton
        │   │   ├── RoundedPanel.cs     # Kenarlıklı kart bileşeni
        │   │   ├── StatusPill.cs       # Canlı bağlantı durumu rozeti
        │   │   └── ChatBubbleFeed.cs   # Avatarlı ve zaman damgalı sohbet baloncuk akışı
        │   └── Forms/
        │       ├── LauncherForm.cs     # Sunucu, İstemci ve Hızlı Demo başlatıcısı
        │       ├── ServerForm.cs       # TCP Sunucu yönetim paneli
        │       └── ClientForm.cs       # Çoklu oda ve DM destekli sohbet istemcisi
        └── Program.cs                  # Uygulama giriş noktası ve global hata yakalayıcı
```

---

## Kurulum ve Çalıştırma Adımları

### Gereksinimler
- Windows 10 veya Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (veya Visual Studio 2022 / 2026 `.NET desktop development` iş yükü)

### Visual Studio ile Çalıştırma
1. Depoyu klonlayın veya indirin.
2. `YMH219-ChatApp.sln` çözüm dosyasını Visual Studio ile açın.
3. **F5** tuşuna basarak uygulamayı derleyip başlatın.

### Komut Satırı (.NET CLI) ile Çalıştırma
```powershell
dotnet build YMH219-ChatApp.sln
dotnet run --project src/YMH219.ChatApp/YMH219.ChatApp.csproj
```
> İsterseniz doğrudan sunucu veya istemci penceresini açmak için `--server` veya `--client` argümanlarını kullanabilirsiniz.

### Kullanım Senaryosu
1. Açılan **Başlatıcı** ekranında tek tıkla test için **Demo Başlat** butonuna tıklayarak 1 Sunucu + 2 İstemci penceresini aynı anda açabilirsiniz.
2. Manuel kullanım için önce **Sunucu Başlatıcıyı Aç** ile sunucuyu başlatın (varsayılan port: `5050`).
3. Ardından bir veya birden fazla **Yeni İstemci Aç** penceresinde Sunucu IP (`127.0.0.1` veya yerel ağdaki sunucu IP adresi), Port (`5050`) ve Kullanıcı Adı bilgilerini girerek **Bağlan** butonuna tıklayın.

---

## Bilinen Sınırlamalar ve Geliştirme Notları

- İletişim yerel ağda düz TCP akışı üzerinden gerçekleşir; internet üzerinden kullanımda TLS/SSL (`SslStream`) şifrelemesi ve kimlik doğrulama katmanı eklenmesi gerekir.
- Mesaj geçmişi bellek içinde tutulur ve isteğe bağlı olarak `.txt` dosyasına dışa aktarılır; kalıcı veritabanı (SQLite vb.) kullanılmamaktadır.
- Farklı bir bilgisayardan yerel ağ (LAN) üzerinden bağlanırken Windows Güvenlik Duvarı'nın seçilen TCP portuna (`5050`) izin vermesi gerekebilir.

---

## Öğrenci Bilgileri

- **Ad Soyad:** Emine Naz Duran
- **Öğrenci Numarası:** `[Öğrenci Numaranızı Buraya Ekleyin]`
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
