<div align="center">

<img src="KepsLocker.WinUI/Assets/app.png" width="110" height="110" alt="KepsLocker Logo" />

# KepsLocker (WinUI 3)

**Valorant İçin Native WinUI 3 + .NET 9 InstaLocker, Kariyer Zirvesi Analizi, Silah Skin İnceleyici & Görünmez (Stealth) Mod Masaüstü Uygulaması**

*Native Windows 10/11 (WinUI 3 / .NET 9) tactical companion for VALORANT featuring sub-second agent auto-locking, career peak rank detection, 20-weapon skin inventory inspection, party detection, anti-AFK simulation, Discord Rich Presence, and offline Stealth Mode.*

<br />

[![Son Sürüm](https://img.shields.io/github/v/release/kepscoder/KepsLocker?style=for-the-badge&label=S%C3%BCr%C3%BCm&color=FF4655)](https://github.com/kepscoder/KepsLocker/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(x64)-0078D4?style=for-the-badge&logo=windows)](https://github.com/kepscoder/KepsLocker/releases/latest)
[![Framework](https://img.shields.io/badge/.NET%209-WinUI%203%20%7C%20C%23-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com)
[![License](https://img.shields.io/badge/Lisans-MIT-F59E0B?style=for-the-badge)](LICENSE)
[![Discord](https://img.shields.io/badge/Discord-Topluluk-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/kxdthnYHUP)

<br />

<h3>
  <a href="https://github.com/kepscoder/KepsLocker/releases/latest">
    ⬇️ Kurulum Dosyasını (Setup) veya Taşınabilir ZIP'i İndir — v1.0.0
  </a>
</h3>

</div>

---

## Ekran Görüntüleri

> *Gizlilik amacıyla maç içi ekran görüntülerindeki oyuncu adları ve `#etiket` bilgileri bulanıklaştırılmıştır.*

<div align="center">
  <p><b>WinUI 3 Ana Dashboard (Canlı Takım, Rakip Ekip, Zirve Rank & Silah Skinleri)</b></p>
  <img src="screenshots/dashboard.png" width="880" alt="KepsLocker Ana Dashboard" />
  <br /><br />
  <p><b>Silah & Skin Envanter İnceleyici</b></p>
  <img src="screenshots/inventory-modal.png" width="760" alt="KepsLocker Silah Skin İnceleyici" />
  <br /><br />
  <table>
    <tr>
      <td align="center" width="54%"><b>Başlatma Modu Seçimi</b></td>
      <td align="center" width="46%"><b>Görünmez (Stealth) Mod Durum Kartı</b></td>
    </tr>
    <tr>
      <td align="center">
        <img src="screenshots/launcher.png" width="460" alt="KepsLocker Başlatma Modu Seçimi" />
      </td>
      <td align="center">
        <img src="screenshots/stealth-card.png" width="350" alt="KepsLocker Görünmez Mod Kartı" />
        <br /><br />
        <img src="screenshots/stealth-mini.png" width="310" alt="KepsLocker Arkadaş Listesi Görünmez Durum" />
      </td>
    </tr>
  </table>
</div>

---

## Öne Çıkan Özellikler

- **⚡ Anında Ajan Kilitleme (InstaLock — 30 Ajan):** Rol filtreleme (`ALL`, `DUEL`, `SMK`, `INIT`, `SENT`) ile ajan seçin; karakter seçim ekranı açıldığı anda yerel Riot Client API üzerinden ajanı otomatik olarak seçip kilitler.
- **👑 Kariyer Zirvesi (Peak Rank) & Canlı MMR Tespiti:** Lobideki ve rakip takımdaki tüm oyuncuların güncel rütbesini, KP puanını, hesap seviyesini ve geçmiş sezonlardaki en yüksek **Zirve Rank** bilgisini gösterir.
- **🔫 Derinlemesine Silah & Skin İnceleyici:** Oyuncuların kuşandığı Vandal, Phantom, Bıçak, Sheriff, Operator ve tüm 20 silah kategorisindeki özel skinleri önizleyin.
- **👥 Parti / Grup (Premade) Tespiti:** Takımınızdaki ikili/üçlü grupları (`GRP 1`, `GRP 2` vb.) renkli rozetlerle anında tespit eder.
- **👻 Görünmez (Stealth) Mod (`KEPSLOCK`):** Arkadaş listenize tamamen çevrimdışı/özel durum kartıyla görünürken oyuna devam etmenizi sağlayan dahili yerel motor (`stealth_engine.dat`).
- **🛡️ Akıllı Anti-AFK Koruması:** İsteğe bağlı açılıp kapatılabilen güvenli AFK önleme mekanizması.
- **🎮 Discord Rich Presence (RPC) & TR/EN Dil Desteği:** Güncel harita, maç skoru ve faz bilgisini Discord profilinizde canlı gösterir; tek tıkla **Türkçe / English** geçişi sunar.

---

## Kurulum & Kullanım

İki farklı kurulum seçeneğinden birini [Releases](https://github.com/kepscoder/KepsLocker/releases/latest) sayfasından indirebilirsiniz:

### Seçenek 1: Kurulum Sihirbazı (Önerilen)
1. **`KepsLocker-Setup-x64.exe`** dosyasını indirin ve çalıştırın.
2. Türkçe veya İngilizce kurulum sihirbazıyla tek tıkla bilgisayarınıza kurun (Başlat Menüsü ve Masaüstü kısayolu otomatik oluşur).

### Seçenek 2: Taşınabilir ZIP Paketi
1. **`KepsLocker-WinUI-x64.zip`** dosyasını indirip bir klasöre çıkarın.
2. **`KepsLocker.exe`** dosyasına çift tıklayın (`.NET 9 + WinUI 3` self-contained paketidir, ek kurulum gerektirmez).

> **Not:** `KepsLocker.exe`, yönetici yetkisiyle çalışan Discord / Riot süreçleriyle Discord Rich Presence (`discord-ipc-0`) uyumluluğu için otomatik yönetici izni (`requireAdministrator`) ile başlatılır.

---

## Mimari & Klasör Yapısı

```text
KepsLocker/
├── KepsLocker.WinUI.sln
├── build_winui.bat                   # Release derleme betiği
├── publish_zip.bat                   # Taşınabilir ZIP paketleme betiği
├── build_installer.bat               # Inno Setup kurulum derleyicisi
├── stealth_engine.dat                # Görünmez (Stealth) mod yerel motoru
├── installer/
│   └── KepsLocker.iss                # Inno Setup 6 kurulum betiği
├── screenshots/                      # Uygulama ekran görüntüleri
└── KepsLocker.WinUI/
    ├── Assets/                       # Uygulama ikonları (app.ico, app.png)
    ├── Data/                         # Ajanlar, haritalar ve sabit yapılandırma
    ├── Helpers/                      # Başlangıç splash ekranı, animasyon ve dönüştürücüler
    ├── Models/                       # Maç, oyuncu, ajan ve silah modelleri
    ├── Services/                     # Riot API, AutoLock, Anti-AFK, Stealth, Discord RPC & Çeviri
    ├── ViewModels/                   # MVVM durum ve canlı maç döngüsü yönetimi
    └── Views/                        # Başlatma penceresi ve WinUI 3 Dashboard sayfaları
```

---

## Kaynaktan Derleme (Build from Source)

**Gereksinimler:** Windows 10 (1809+) / Windows 11 (x64), [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) *(Kurulum dosyası için ek olarak [Inno Setup 6](https://jrsoftware.org/isinfo.php))*

```powershell
# Release derleme
dotnet build KepsLocker.WinUI\KepsLocker.WinUI.csproj -c Release -p:Platform=x64

# Self-contained yayınlama
dotnet publish KepsLocker.WinUI\KepsLocker.WinUI.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -o dist_winui\KepsLocker
```

---

## Güvenlik & Sorumluluk Reddi

- **Bellek Müdahalesi / DLL Enjeksiyonu Yoktur:** KepsLocker yalnızca Riot Client'ın yerel istemci API uç noktaları üzerinden çalışır; oyun belleğine veya oyun dosyalarına müdahale etmez.
- Bu yazılım yalnızca **kişisel kullanım ve eğitim amacıyla** paylaşılmıştır; kullanımdan doğabilecek tüm sorumluluk kullanıcıya aittir.

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) ile lisanslanmıştır.
