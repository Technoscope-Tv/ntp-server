# Technoscope NTP Server · Kullanım kılavuzu {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Ana ekran](../ekran/ntp-tr-acik.png)

## Ne işe yarar? {#ne}

Bu program Windows bilgisayarı ağdaki cihazlar için bir **saat (NTP) sunucusuna** çevirir. İnternet olmayan yayın ağlarında kameraların, intercom sistemlerinin, kayıt cihazlarının ve bilgisayarların saati aynı olur; loglar ve kayıt dosyalarının zamanları birbirini tutar.

Program açıkken çalışır, kapatınca durur. Kurulum gerekmez.

> Bu bir NTP sunucusudur; doğruluğu milisaniye seviyesindedir. Dante, AES67 ve SMPTE ST 2110'un kullandığı **PTP** saati değildir, onun yerine geçmez.

## Hızlı başlangıç {#hizli}

1. Zip'i indirin, açın, exe'ye çift tıklayın. Yönetici izni sorulursa **Evet** deyin (güvenlik duvarı kuralı ve Windows Saat hizmeti için).
2. **Ağ kartı** listesinden cihazların bağlı olduğu kartı seçin. Altında cihazlara yazılacak adres görünür.
3. **Saat kaynağını** seçin: bu bilgisayarın saati ya da başka bir NTP sunucusu.
4. **Başlat**'a basın.
5. Cihazların ayarlarında NTP sunucusu olarak programın gösterdiği adresi yazın.

> Windows "bilinmeyen yayıncı" uyarısı verirse: **Ek bilgi → Yine de çalıştır**.

## Ağ kartı {#kart}

- Sunucu seçtiğiniz kartta cevap verir. **Tüm ağ kartlarında cevap ver** işaretlenirse bütün kartlarda çalışır ve cevap verilecek adresler listelenir.
- Kartın adresi yoksa ya da kablo takılı değilse program uyarır. Karta adres vermek için [IP Setup](https://github.com/Technoscope-Tv/ip-setup) aracını kullanabilirsiniz.

## Saat kaynağı {#kaynak}

- **Bu bilgisayarın saati:** Cihazlar bu bilgisayarın saatini alır. Kapalı ağlar için en basit yoldur. Bilgisayarın saatini önceden doğru ayarlayın.
- **Başka bir NTP sunucusundan al:** Program 64 saniyede bir seçtiğiniz sunucuya sorar (her seferinde 4 ölçüm, en kısa gecikmeli olan kullanılır). **Bilgisayarın saati değiştirilmez**; düzeltme sadece cihazlara dağıtılan saate uygulanır.
- Listede hazır sunucular vardır: NTP Pool (dünya, Avrupa, Almanya, Türkiye), PTB (Almanya resmi saati), TÜBİTAK UME (Türkiye resmi saati), NIST, Cloudflare, Microsoft, Apple, Google. Başka bir cihazın ya da kendi sunucunuzun adresini seçeneğin altındaki kutuya elle yazabilirsiniz (`10.1.1.1` ya da `saat.firma.local:123`). Kutuya tıklayınca bu seçenek kendiliğinden işaretlenir.
- **Dene** düğmesi sunucuya bir kez sorar; stratum, gecikme ve bu bilgisayarın saat farkını gösterir.

> Google'ın sunucusu artık saniyeleri yayar (smear). Aynı ağda Google ile diğer sunucuları karıştırmayın.

## Stratum {#stratum}

Stratum, saat kaynağına uzaklığı gösterir (küçük = kaynağa yakın).

- Bu bilgisayarın saati kullanılıyorsa stratumu siz seçersiniz; **10 önerilir**. Böylece ağda daha iyi bir saat kaynağı varsa cihazlar onu tercih eder.
- Başka bir sunucudan alınıyorsa stratum kendiliğinden o sunucunun değeri + 1 olur.

## Saat isteyen cihazlar {#liste}

Saat isteyen her cihaz listede görünür: IP adresi, cihaz adı, üretici, istek sayısı, son istek zamanı ve **saat farkı**.

- **Saat farkı:** Cihazın son isteğinde gönderdiği kendi saati ile bu sunucunun saati arasındaki fark. İlk istekte büyük olabilir, cihaz eşitlendikçe küçülür. Bazı cihazlar bu alana saat yazmaz; o zaman `—` görünür.
- **Excel'e aktar:** Listeyi renkli, filtreli bir `.xlsx` dosyasına kaydeder.
- Saatin altında toplam cevap ve cihaz sayısı görünür; alttaki kutuda program mesajları vardır.

## Doğru çalışma {#dogruluk}

- NTPv1–v4 istemcilerine cevap verir; Windows'un 100 ns çözünürlüklü saatini kullanır.
- Üst sunucuya hiç ulaşılamazsa cihazlara **"eşitli değil"** bildirilir (stratum 16); yanlış saat dağıtılmaz. Önceden eşitlenmişse son düzeltmeyle devam edilir.

## Windows Saat hizmeti {#w32time}

123 numaralı portu Windows Saat hizmeti (W32Time) kullanıyorsa program sorar: **Evet** derseniz hizmet program açıkken durdurulur, program kapanınca yeniden başlatılır.


## Güncelleme {#guncelleme}

Program açılışta internetten yeni sürüm olup olmadığına bir kez bakar. İnternet yoksa hiçbir şey göstermez.

- **Güncellemeleri denetle:** Başlıktaki bu bağlantıyla istediğiniz zaman bakabilirsiniz. Program yeni sürüm olup olmadığını ya da internete ulaşamadığını söyler.
- Yeni sürüm varsa başlıkta "by Kamil Özgen · Technoscope" yazısının yerinde sarı bir bağlantı çıkar: **Yeni sürüm vX.Y hazır · Güncelle**.
- Bağlantıya basınca program onay ister. **Evet** derseniz yeni sürümü indirir, aynı klasöre koyar, yeni sürümü açar ve eski exe'yi siler.
- Program kendiliğinden hiçbir şey kurmaz. Siz basmadıkça bir şey değişmez.
- NTP sunucusu çalışıyorsa önce durdurun.
- Ayarlarınız korunur.
- Program yazılamayan bir klasördeyse sürüm sayfası tarayıcıda açılır; yeni zip'i oradan indirin.
- Masaüstündeki kısayol güncellemeden sonra kendiliğinden yeni sürümü gösterir.

## Masaüstü kısayolu {#kisayol}

Pencerenin altındaki **Masaüstüne kısayol oluştur** düğmesi masaüstüne "NTP Server" kısayolunu koyar; eski adlı kısayol yeni adı alır. Program klasörünü taşırsanız düğmeye yeniden basın.

## Saatin yanında ve Windows ile başlatma {#tepsi}

- **Program ikinci kez açılmaz:** Açıkken kısayola basarsanız açık olan pencere öne gelir.
- **Çarpıya basınca kapanmasın, saatin yanında çalışsın:** Çarpı pencereyi gizler. Simgeye tıklayınca geri gelir, sağ tıkta **Çıkış** vardır. **Kapat** düğmesi programdan çıkar.
- **Windows ile başlat:** Program oturum açınca kendiliğinden açılır (Görev Zamanlayıcı ile, yönetici izni sormadan).
- **Windows açılışında saatin yanında başlasın:** Yalnız Windows açarken gizli başlar.
- **Windows açılışında NTP sunucusu da başlasın:** Son ayarlarla sunucu kendiliğinden başlar. 123 numaralı port Windows Saat hizmetindeyse program yine sorar.

## Sorun giderme {#sorunlar}

**"123 numaralı port kullanımda"**
Başka bir NTP programı (Meinberg NTP, başka bir zaman sunucusu) ya da Windows Saat hizmeti açık olabilir. O programı kapatın ya da hizmetin durdurulmasına izin verin.

**Cihaz listede görünmüyor**
Cihazdaki NTP sunucusu adresini kontrol edin. Programı yönetici olarak çalıştırın ki güvenlik duvarı kuralı eklensin (UDP 123 gelen). Cihaz ile bilgisayar aynı ağda mı, kontrol edin.

**"Üst sunucuya ulaşılamadı"**
İnternet bağlantısını ve güvenlik duvarını (UDP 123 giden) kontrol edin; **Dene** ile başka bir sunucu deneyin. Kapalı ağda **Bu bilgisayarın saati**ni seçin.

**Cihazın saat farkı büyük kalıyor**
Bazı cihazlar saati birkaç dakikada bir ya da sadece açılışta sorar. Cihazı yeniden başlatın ya da cihazdaki eşitleme aralığını kısaltın.

## Ayarlar {#ayarlar}

Dil, tema, kart ve kaynak seçimleri `%AppData%\Technoscope\NtpSunucu.txt` dosyasında saklanır.

## İletişim {#iletisim}

Soru ve öneriler için programdaki **İletişim** bağlantısı ya da info@technoscopetv.com. Yeni sürümler: [github.com/Technoscope-Tv/ntp-server](https://github.com/Technoscope-Tv/ntp-server). Videolar: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
