# Technoscope NTP Sunucusu

**Kamera, intercom ve yayın cihazları için saat sunucusu** · *Time server for cameras, intercoms and broadcast devices* · *Zeitserver für Kameras, Intercoms und Sendetechnik*

by **Kamil Özgen · Technoscope**

🇹🇷 [Türkçe](#türkçe) · 🇬🇧 [English](#english) · 🇩🇪 [Deutsch](#deutsch)

<img src="ekran/ntp-tr-acik.png" alt="Technoscope NTP Sunucusu" width="520">

---

## Türkçe

Windows bilgisayarınızı ağdaki cihazlar için bir NTP (saat) sunucusuna çevirir. İnternet olmayan izole ağlarda kameraların, intercom sistemlerinin, kayıt cihazlarının ve bilgisayarların saati aynı olsun diye yapıldı.

### Özellikler
- **İki saat kaynağı:** bu bilgisayarın saati, ya da başka bir NTP sunucusu (ör. `pool.ntp.org` veya şirketteki bir sunucu). İkinci durumda bilgisayarın saati değiştirilmez; düzeltme sadece dağıtılan saate uygulanır.
- **Tek kart ya da tüm kartlar:** seçtiğiniz ağ kartında ya da hepsinde cevap verir. Cihazlara yazmanız gereken adresi gösterir.
- **Saat isteyen cihazlar listesi:** IP, cihaz adı, üretici, istek sayısı, son istek ve cihazın saat farkı. Excel'e aktarılabilir.
- **Doğru çalışma:** NTPv1–v4 istemcilerine cevap verir, 100 ns çözünürlüklü Windows saatini kullanır. Üst sunucuya ulaşılamazsa cihazlara "eşitli değil" bildirir, yanlış saat dağıtmaz.
- **Windows Saat hizmeti:** 123 numaralı portu kullanıyorsa, izninizle program açıkken durdurur, kapatınca yeniden başlatır.
- **Kullanım kılavuzu:** programda **?** ya da **F1** (internetsiz) · [Türkçe](kilavuz/tr.md) · [English](kilavuz/en.md) · [Deutsch](kilavuz/de.md)
- **Türkçe, English, Deutsch** · koyu / açık tema

### İndirme ve kullanım
1. [**Releases**](https://github.com/Technoscope-Tv/ntp-sunucusu/releases/latest) sayfasından son sürümün zip dosyasını indirin, açın, exe'ye çift tıklayın.
2. Yönetici izni ister (güvenlik duvarı izni için); **Evet**'e tıklayın.
3. Ağ kartını ve saat kaynağını seçin, **Başlat**'a basın.
4. Cihazların ayarlarında NTP sunucusu olarak programın gösterdiği adresi yazın.

Kurulum gerekmez. Windows 10 ve 11'de çalışır. Program imzasız olduğu için Windows "bilinmeyen yayıncı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

> **Not:** Bu bir NTP sunucusudur; doğruluğu milisaniye seviyesindedir. Dante, AES67 ve SMPTE ST 2110'un kullandığı PTP saati değildir.

---

## English

Turns your Windows PC into an NTP (time) server for the devices on the network. Made so that cameras, intercoms, recorders and computers share the same time on isolated networks without internet.

### Features
- **Two time sources:** this computer's clock, or another NTP server (e.g. `pool.ntp.org` or a company server). In the second case the PC clock is not changed; the correction is applied only to the time served.
- **One card or all cards:** answers on the selected network card or on all of them, and shows the address to enter on the devices
- **Device list:** IP, device name, manufacturer, requests, last request and the device's clock offset; export to Excel
- **Done right:** answers NTPv1–v4 clients and uses the 100 ns Windows clock. If the upstream server is unreachable, devices are told "not synchronised" instead of getting a wrong time.
- **Windows Time service:** if it holds port 123, the program can stop it while running (with your permission) and restarts it on close
- **User manual:** **?** or **F1** in the program (offline) · [English](kilavuz/en.md)
- **Türkçe, English, Deutsch** · dark / light theme

Download the zip from [**Releases**](https://github.com/Technoscope-Tv/ntp-sunucusu/releases/latest), unzip, run the exe and click **Yes** for administrator rights. No installation needed. Windows 10/11.

> **Note:** This is an NTP server with millisecond accuracy. It is not the PTP clock used by Dante, AES67 and SMPTE ST 2110.

---

## Deutsch

Macht Ihren Windows-PC zum NTP-Zeitserver für die Geräte im Netz. Damit Kameras, Intercoms, Recorder und Computer auch in isolierten Netzen ohne Internet dieselbe Uhrzeit haben.

### Funktionen
- **Zwei Zeitquellen:** die Uhr dieses Computers oder ein anderer NTP-Server (z. B. `pool.ntp.org` oder ein Firmenserver). Im zweiten Fall bleibt die PC-Uhr unverändert; die Korrektur gilt nur für die verteilte Zeit.
- **Eine Karte oder alle:** antwortet auf der gewählten Netzwerkkarte oder auf allen und zeigt die Adresse, die in den Geräten einzutragen ist
- **Geräteliste:** IP, Gerätename, Hersteller, Anfragen, letzte Anfrage und Zeitabweichung des Geräts; Excel-Export
- **Sauber umgesetzt:** antwortet NTPv1–v4-Clients und nutzt die 100-ns-Uhr von Windows. Ist der übergeordnete Server nicht erreichbar, erhalten die Geräte „nicht synchronisiert“ statt einer falschen Zeit.
- **Windows-Zeitdienst:** belegt er Port 123, kann das Programm ihn (mit Ihrer Zustimmung) während der Laufzeit stoppen und startet ihn beim Schließen neu
- **Handbuch:** **?** oder **F1** im Programm (offline) · [Deutsch](kilavuz/de.md)
- **Türkçe, English, Deutsch** · dunkles / helles Design

Zip unter [**Releases**](https://github.com/Technoscope-Tv/ntp-sunucusu/releases/latest) herunterladen, entpacken, exe starten und Administratorrechte mit **Ja** bestätigen. Keine Installation nötig. Windows 10/11.

> **Hinweis:** Dies ist ein NTP-Server mit Millisekunden-Genauigkeit, nicht die PTP-Uhr von Dante, AES67 und SMPTE ST 2110.

---

Kaynak kodu zip içinde ve bu sayfada · *Source code in the zip and on this page* · *Quellcode im Zip und auf dieser Seite*

Üretici listesi: IEEE OUI kaydı, [Wireshark](https://www.wireshark.org/)'ın `manuf` dosyası üzerinden.

© 2026 Kamil Özgen · Technoscope — [MIT License](LICENSE)
