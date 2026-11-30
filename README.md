# 💬 YMH219 - İstemci-Sunucu Chat Uygulaması (TCP/IP)

![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![.NET](https://img.shields.io/badge/.NET%2010.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Windows Forms](https://img.shields.io/badge/Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![TCP/IP](https://img.shields.io/badge/TCP%2FIP-Sockets-0F172A?style=for-the-badge)

**Nesne Tabanlı Programlama (YMH 219)** dersi kapsamında geliştirilmiş, `TcpListener` ve `TcpClient` sınıflarını kullanarak aynı bilgisayarda (`127.0.0.1`) veya aynı yerel ağda (`LAN`) çoklu istemci sohbeti, özel mesajlaşma ve sohbet geçmişi dışa aktarma özellikleri sunan asenkron (`async`/`await`) C# Windows Forms uygulamasıdır.

---

## 🛠️ Kullanılan Teknolojiler ve NuGet Paketleri

| Kategori | Teknoloji / Kütüphane |
| :--- | :--- |
| **Programlama Dili** | C# |
| **Platform & Çerçeve** | .NET 10.0 (`net10.0-windows` - Windows Forms) |
| **Ağ İletişimi** | `System.Net.Sockets` (`TcpListener`, `TcpClient`, `NetworkStream`) |
| **Akış & Serileştirme** | `System.IO` (`StreamReader`, `StreamWriter`), `System.Text.Json` |
| **Eşzamanlılık** | `async`/`await`, `ConcurrentDictionary`, `SemaphoreSlim`, `CancellationToken` |
| **Harici NuGet Paketi** | Gerekmemektedir (Yerleşik .NET kütüphaneleri kullanılmıştır) |

---

## 🧱 Nesne Tabanlı Sınıf Tasarımı

| Sınıf / Tür | Sorumluluk |
| :--- | :--- |
| `ChatPacket` & `PacketType` | TCP akışı üzerinde satır bazlı JSON formatında iletilen paket modelini (gönderen, alıcı, mesaj içeriği, zaman damgası, çevrimiçi kullanıcı listesi) temsil eder. |
| `ConnectedClientInfo` | Sunucuya bağlı istemcilerin kullanıcı adı, `IP:Port` uç noktası ve bağlanma saatini kapsüller. |
| `ChatServer` | `TcpListener` ile gelen bağlantıları asenkron kabul eder, kullanıcı adı çakışmalarını denetler, genel oda yayını (`Broadcast`) ve özel mesaj (`DirectMessage`) yönlendirmesini yönetir. |
| `ChatClient` | `TcpClient` ile zaman aşımı kontrollü bağlantı kurar, `StreamReader`/`StreamWriter` üzerinden mesaj alışverişini yürütür ve ağ kopmalarını yakalar. |
| `ChatHistoryService` | İstemci sohbet geçmişini veya sunucu olay günlüğünü UTF-8 kodlamalı `.txt` dosyasına kaydeder. |
| `ServerForm`, `ClientForm`, `LauncherForm` | İş parçacığı güvenli (`InvokeRequired` / `BeginInvoke`) kullanıcı arayüzü formları. |

---

## ✨ Uygulamanın Temel Özellikleri

- **Çoklu İstemci ve Yerel Ağ Desteği:** Aynı anda birden fazla istemci aynı sohbet odasına katılabilir; hem `127.0.0.1` hem de yerel ağ IP adresi üzerinden çalışır.
- **Kullanıcı Adı Doğrulaması:** İstemciler seçtikleri kullanıcı adı ile bağlanır; aynı kullanıcı adıyla ikinci bir bağlantıya sunucu tarafından izin verilmez.
- **Zaman Damgalı Genel ve Özel Mesajlaşma:** Tüm mesajlar `[SS:dd:ss]` zaman bilgisiyle gösterilir; sol listeden bir katılımcı seçilerek yalnızca o kişiye **`[ÖZEL]`** mesaj gönderilebilir.
- **Canlı Sunucu Yönetim Paneli:** Bağlanan/ayrılan istemcilerin kullanıcı adı, `IP:Port` ve saat bilgileri anlık güncellenir; sunucu tüm odaya duyuru gönderebilir.
- **Çökme Önleyici Hata Yönetimi:** Kapalı sunucuya bağlanma, zaman aşımı veya ani bağlantı kopması durumlarında uygulama kapanmadan kullanıcı arayüzünde anlaşılır uyarı gösterilir.
- **Mesaj Geçmişini Kaydetme:** Hem sunucu günlüğü hem de istemci sohbet geçmişi `.txt` dosyası olarak dışa aktarılabilir.

---

## 🚀 Kurulum ve Çalıştırma Adımları

1. Depoyu bilgisayarınıza klonlayın:
   ```bash
   git clone https://github.com/SaedAbdulRahim/YMH219-ChatApp.git
   cd YMH219-ChatApp
   ```
2. **`ChatApp.slnx`** dosyasını **Visual Studio** ile açıp **`F5`** tuşuna basın **veya** terminalden başlatın:
   ```bash
   dotnet run --project src/ChatApp/ChatApp.csproj
   ```
3. Açılan başlatıcı penceresinden:
   - **`Hızlı Test: Sunucu + 2 İstemci Başlat`** butonuna tıklayarak tek tıkla hazır test ortamını açabilir,
   - Veya ayrı ayrı uygulama örnekleri çalıştırarak birinde **Sunucu** (`--server`), diğerlerinde **İstemci** (`--client`) penceresini açabilirsiniz.

---

## 📸 Ekran Görüntüleri

### 1. Sunucu (Server) Ekranı — Bağlı İstemciler ve Canlı Mesaj Günlüğü
![Sunucu Ekranı](screenshots/01-sunucu-ekrani.png)

### 2. İstemci (Client) Ekranı — Genel Oda, Özel Mesaj ve Sunucu Duyurusu
![İstemci Sohbet Ekranı](screenshots/02-istemci-sohbet.png)

### 3. Bağlantı Hatası Yönetimi (Uygulama Kapanmadan Uyarı Gösterimi)
![Bağlantı Hatası](screenshots/03-baglanti-hatasi.png)

---

## 📌 Bilinen Sınırlamalar / Geliştirme Notları

- İletişim yerel ağ ve eğitim amaçlı düz TCP akışı üzerinden yapılmaktadır; uçtan uca TLS şifrelemesi eklenmemiştir.
- Yerel ağdaki (LAN) farklı iki bilgisayar arasında bağlantı kurarken sunucu bilgisayarında Windows Güvenlik Duvarı üzerinden seçilen TCP portuna (varsayılan `5000`) izin verilmesi gerekebilir.

---

## 👤 Öğrenci Bilgileri

- **Ad Soyad:** Saed Abdul Rahim
- **Öğrenci Numarası:** 260541332
