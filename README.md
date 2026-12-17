# viztools

## Uygulama oluşturma

1. [uygulama_olustur.bat](uygulama_olustur.bat) dosyasını açın. Oluşturucu Engine bağlantısı kurmadan çalışır.
2. **Kaynak → Kayıtlı projeler** bölümünde önceden okunan bir proje seçin. Yeni bir proje için **.via arşivi → Program klasörünü aç** yolunu kullanın. Tek sahne için **Önceki taramalar** bölümünde adıyla arama yapabilirsiniz.
3. Program adlarını, KJ sürümlerini ve **Sahneleri seç** listesini kontrol edin. **Açılış yap** ile ilk programı seçin. Kayıtlı projelerde bandı tanınmayan KJ sahneleri başlangıçta işaretlenmez.
4. **Tasarıma geç** düğmesine basın. Uygulama adını ve çıktı klasörünü kontrol edin. **Üret ve derle** ile Windows projesini oluşturun. Aynı adlı bir klasör varsa oluşturucu yeni bir klasör önerir.
5. **Çıktı klasörünü aç** düğmesine basın ve **Prova_Ac.bat** dosyasını çalıştırın. Bu kısayol derlenen masaüstü uygulamasını çevrimdışı açar. Verdiğiniz komutları **Komutları gör** ile inceleyebilirsiniz. Prova sırasında yaptığınız içerik değişiklikleri çıkışta silinir.

Üst menüdeki **Prova**, seçili KJ sahnesinin web simülasyonudur. Oluşturulan masaüstü uygulamasının bütün ekranlarını görmek için **Prova_Ac.bat** kullanın.

### Visual Studio'da tasarımı düzenleme

Yeni bir çıktı klasörüne üretin. Çözümü (`.slnx` veya `.sln`) Visual Studio'da açın, derleyin ve Çözüm Gezgini'nde aşağıdaki dosyalardan birini seçip **Shift + F7** tuşlarına basın. Tasarımı açmak için uygulamayı çalıştırmanız gerekmez.

| Dosya | Düzenlenebilen bölüm |
|---|---|
| `Main.cs` | Ana pencere, KJ editörü, hızlı giriş, açılış programının kumanda düğmeleri |
| `GrafikForm.cs` | Grafik penceresi, sekme alanı ve motor durumu |
| `GrafikSayfasi.cs` | Grafik listesi, içerik alanı ve VER / AL düğmeleri |
| `GrafikAlani.cs`, `SkorSatiri.cs` | Grafik metinleri ve skor satırlarının ortak tasarımı |
| `KelebekForm.cs` | Kelebek araması, liste, önizleme ve kumanda |
| `KelebekSatiri.cs`, `KelebekAciklama.cs`, `KelebekTelefon.cs` | İsim ve ünvan satırı, açıklama metni ve telefon fotoğrafı |

Örneğin tüm skor satırlarındaki artı düğmesini büyütmek için **SkorSatiri.cs** tasarımını açın. Kontrollerin `Name`, `Tag` ve olay bağlantılarını koruyun. Sahneye bağlı sekmeler, tekrarlanan satır sayısı, tablo hücreleri, saha dizilişi ve diğer programların kumanda tuşları çalışma sırasında oluşturulur. Sonucu görmek için yeniden derleyip **Prova_Ac.bat** ile açın.

Normal sahne güncellemesi Designer dosyalarını korur. Ana formun son üretilen halinin özeti proje içindeki `.viztools/Main.Designer.sha256` dosyasında tutulur. Ana form elle değişmişse veya bu dosya yoksa yerleşim yenilemesi de ana formu atlar ve rapora yazar. Bu durumda yeni düğmeleri karşılaştırmak için ayrı klasöre üretin. Eski projelerin ana formu otomatik olarak yeni tasarıma taşınmaz.

## Prova

1. [prova.bat](prova.bat) dosyasını açın. Panel `http://127.0.0.1:8766` adresinde simülasyonla başlar. **Engine’i kontrol et** düğmesine basana kadar bağlantı kurmaz.
2. **Sahne** bölümünde bir `.via` seçip **Tek sahne aç** düğmesine basın. **Prova** sekmesine geçin. İlk KJ işleminde araç ortak komut motorunu geçici klasörde .NET 8 SDK ile derler. Arşivden gelen metinler veri olarak işlenir. Graphic Hub yolu, Engine ve veritabanı gerekmez.
3. Bantta üst satırı yazıp **VER** ile başlayın. İçeriği değiştirin, alt satırı doldurun, sonra temizleyin. **GÜNCELLE**, **AL**, **Tümünü al** ve **Geri al** ile komut sırasını kontrol edin. Döküm en son adım üstte gösterilir. İndirilen dosya kronolojiktir.
4. **Uygulama → Sorular** altında belirsiz metin yollarını ve yuva davranışını seçebilirsiniz. Kararlar sahne adıyla `ogrenilen/` klasöründe yerel JSON olarak saklanır. Aynı adlı sahnelerde seçimlerinizi kontrol edin. Yeni kararlarla prova planı değişirse geçmiş sıfırlanır.
5. **Görüntü kontrolü** ile aynı boyutta iki PNG veya JPEG seçin. Bir kanalın mutlak farkı toleransı aşarsa piksel kırmızı gösterilir. Kareler tarayıcıda kalır. Bu araç ekranı kendiliğinden kaydetmez.

### KJ paneli

**Uygulama → KJ paneli** görünümünde oluşturulacak masaüstü ekranını inceleyin. Yeni uygulamalarda solda bölüm araması ve hızlı giriş, ortada KJ listesi ve seçili satırın editörü, sağda yayın kumandası bulunur. Editördeki değişiklikler tabloya yansır. Kalıcı kayıt için **KAYDET** kullanın.

Standart düzende tek satırlı bantlarda **SADECE VERİ** açık bant seçildiğinde kullanılabilir. Çift satırlı bantlarda **TEKLİ KJ VER** ve **ÇİFTLİ KJ VER** yer alır. **Prova** sekmesinde grafik adını arayıp işlemlerin ürettiği komutları simülasyonda kontrol edebilirsiniz.

### Grafik penceresini çevrimdışı deneme

[grafik_prova.bat](grafik_prova.bat) kayıtlı örnek projeden spor, kelebek, açıklama, telefon, Flot ve eleme ekranlarını üretir. Başka bir proje için `python grafik_prova.py <tarama-klasörü>` kullanın. Python ve .NET 8 SDK gereklidir. Bu denemede ağ istemcisi derlenmez. F12 ile üretilen komutları inceleyebilirsiniz. Değişiklikler kapanınca silinir.

Fikstür tablosunda bir maç seçip sağdan tekli fikstür veya sonuç ekranına aktarın. Puan durumunda ilk sayfa açılınca ikinci sayfa etkinleşir. Dizilişte İlk 11'den aktarım yapılabilir. Bir oyuncuyu diğerinin üzerine sürüklemek listedeki ad ve numaraları değiştirir. Saha çizimi yerel bir önizlemedir. Koordinat göndermez. Açıklama ekranında fotoğraflı ve fotoğrafsız sürümler arasında geçerken metin aktarılır. Görseller elle seçilir. Maç, skor, saat ve kadro için harici canlı veri alınmaz.

Üretilen normal WinForms uygulamasında GRAFİK-1 gerçek komut gönderebilir. Sayfa, resim, katman ve animasyon davranışını test çıkışında ayrıca kontrol edin. Bağımsız çıkış animasyonu olmayan grafiklerde AL katmanı boşaltır.

### Transition Logic

**Sahne → Önceki taramalar → ShowHaber2016-2 → Prova** yolunu izleyin. HABER verin, metni değiştirin ve **SADECE VERİ** ile **TEKRAR VER** işlemlerinin komutlarını karşılaştırın. SON DAKİKA kartında açık bandın metnini kopyalayıp VER ve AL işlemlerini deneyin. [Analiz ve ayarlar](TRANSITION_LOGIC.md)

### Yerel Viz Engine ile görüntü testi

1. Viz Artist’te test sahnesini ana katmanda açın. Engine komut portu yalnızca `127.0.0.1:6100` olarak kullanılabilir. Prova sahne yüklemez veya kaydetmez.
2. Panelde aynı sahnenin arşivini açıp **Prova** sekmesinde bir kart seçin. **Engine’i kontrol et** ile sahne adını ve ON AIR durumunu okuyun. Planda sahne yolu varsa o da karşılaştırılır. FLOT gibi dış bir kart seçtiyseniz ilgili dış sahneyi Artist’te açın.
3. Çıkışın test için ayrıldığından emin olun. **Komut gönderimini aç** ile boş bir işlem geçmişi başlar. Yeni VER, AL ve kısayol işlemleri açık sahneyi değiştirir. Önceki simülasyon gönderilmez. Engine yanıtı görüntünün doğru olduğunu kanıtlamaz. Artist’te sonucu izleyin.
4. Gerçek bekleme süreleri uygulanır. Otomatik AL için Prova sekmesini açık tutun. Sahne veya ON AIR durumu değişirse gönderim durur. Bağlantı kesilirse komutlar otomatik tekrarlanmaz. Son komut çalışmış olabilir, görüntüyü kontrol edin.
5. Testi bitirirken önce açık grafikleri alın, ardından **Simülasyona dön** düğmesine basın. Bu düğme çıkış komutu göndermez. Farklı bir sahne için yeniden kontrol gerekir.

Yerel gönderimde kayıtlı sahne ayarları kullanılır. Özel JSON denemeleri, geçmişi geri alma ve elle zaman ilerletme simülasyonda kullanılabilir. Görsel yolu yerel disk biçiminde olmalıdır. Ham komut ve başka Engine adresi kabul edilmez. Tamamen çevrimdışı çalışmak için `python -B -X utf8 vizscan_web.py --offline --port 8766` kullanın.

### HT Spor denemesi

`samples/HT_SPOR_KJ_v5.via` açıldığında [haber profili](reji.haber.json) ve sahneye kayıtlı eşlemeler birlikte kullanılır. Özel dosya seçmeniz gerekmez.

1. Tekli A, tekli B, çiftli C/D, tekli E verin. Değişimde iki yazı yuvasını, renkleri ve fonu kontrol edin.
2. Bant, program logosu ve isimliği açın. Bant kartındaki **AL** sonrası logo ve isimlik kalır. Bandı yeniden verip **F7** ile üçünü birlikte alın. **F8** kilit süresi dolmuş alanların çıkışlarını çağırır.
3. Ürün yerleştirmeyi açın. İki saniye sonra bant verin. Yazı çıkmalı, 300 ms beklenmeli ve otomatik çıkış iptal olmalı. Ürünü tekrar açıp prova saatini 10000 ms ilerletin. Bu kez otomatik çıkışı görmelisiniz. Hızlı basışı denemek için işlem aralığını 200 ms yapın ve ardından 2000 ms'ye geri alın.
4. Lokasyon ve program logosunda ikinci VER grafiği alır. İsimden telefona geçişte 250 ms, fotolu telefonu yenilerken 650 ms ve 250 ms beklenir. Kestirmeler Prova panelinde düğme olarak, üretilen uygulamada logo düğmesinin sağ tık menüsünde görünür.
5. **FLOT** kartında motoru seçin. Görsel modunda başlık ve dosya yolunu, DVE modunda başlık ve metni girin. **SONRAKİ SAYFA** seçili içeriği günceller. Mod veya motor değiştirmeden önce **AL** kullanın. Dış sahne hedefleri KJ arşivinden doğrulanamaz. Prova görsel dosyasını açmaz.

Bu davranış, giriş scriptinde bulunan kaynakların aynı geçişte birden çok hedefe kopyalanmasıyla tanınır. Varsayılan seçim **Yalnızca prova**. Yeni WinForms uygulamasına almak için **Uygulama → Sorular → Uygulamaya ekle** seçimini kullanın. Üretilen uygulamada **SAYFALAR** düğmesinden veya **GRAFİK → Sayfalar** menüsünden açılır. Üretilen çalıştırılabilir dosya normal kullanımda gerçek Viz komutu gönderebilir. Çevrimdışı test için prova panelinde kalın.

### Kapsam ve karşılaştırma

Prova ve WinForms, KJ için aynı komut motorunu kullanır. Prova saati her işlemden önce seçilen süre kadar, işlem içinde de komut beklemeleri kadar ilerler. Tarayıcıda beklemek saati ilerletmez. Tasarım ekranındaki yerleşim değişiklikleri, fiziksel bağlantılar ve animasyonun görünümü simülasyona dahil değildir. Özel reji JSON'unu **Prova** içinde seçmek yalnızca o oturumu etkiler. [Ortak kuralları inceleyin](REJI_KURALLARI.md).

Yerel model, kayıtlı dökümlerdeki benzer girişlerden rol önerir. Öneri için en az iki farklı örneğin aynı yönde oy vermesi gerekir. Model kendiliğinden operatör yanıtı kaydetmez. Ayrıntılı analiz ve denetim raporları `scenes/` altında oluşturulur. Script kaynakları ve ham eylemler yeni tarama JSON'una eklenmez.

Yerel örnekler varsa aşağıdaki komutlar karşılaştırmayı ve testleri çalıştırır.

```powershell
python -B -X utf8 karsilastir.py samples/HT_SPOR_KJ_v5.via samples/ht2026.via samples/seperator.via --rapor scenes/PROVA_RAPORU.md
python -B -X utf8 -m unittest discover -s tests
node tests/prova_web.js
```

Raporda ilk tablo kayıtlı taramaları kullanıcı yanıtları olmadan ölçer. Arşiv tablolarında yerel tercihler açıktır. `0/0` ölçülebilir örnek bulunmadığını gösterir.

## Uygulama üretimi

Viz Engine sahnesinden **C# WinForms reji kumanda uygulaması** üreten araç.

Viz Artist'te açık bir KJ sahnesine bakar, içindeki grafiklerden (bantlar, kulakçıklar,
isimlik, logo vb.) reji panelini çıkarır ve çalışır bir Visual Studio çözümü yazıp derler.
Sahne değişince aynı uygulamayı günceller; elle eklenen kod ve butonlar korunur.
Kelebek (bölünmüş ekran) sahneleri de taranıp uygulamaya KELEBEK penceresi olarak eklenir.

Uygulamanın sahneyi nasıl sürdüğü (hangi animasyon ne zaman oynar, AL ne gönderir, isim ve
telefon nasıl değişir) canlıda çalışan reji uygulamalarının kodu okunarak çıkarıldı:
[REJI_KALIPLARI.md](REJI_KALIPLARI.md).

Sahne tarayıcısı yalnızca okur. Prova panelinde açıkça etkinleştirilen yerel gönderim, açık sahneye metin, görsel ve animasyon komutları yollar. Veritabanı bağlantısı kullanılmaz.

## .via arşivini çevrimdışı inceleme

Engine bağlantısı kurmadan arşivdeki her sahnenin özetini veya tek bir director'ın
doğrudan bağlı kanallarını, olaylarını ve action metinlerini görebilirsiniz.

~~~powershell
python via_incele.py samples/ht2026.via
python via_incele.py samples/ht2026.via --scene 2026_HT_KJ_dev2
python via_incele.py samples/HT_SPOR_KJ_v5.via --director KJ_TEK_1
python via_incele.py samples/HT_SPOR_KJ_v5.via --davranis md
python via_incele.py samples/HT_SPOR_KJ_v5.via --davranis json
~~~

`--davranis` yalnızca arşiv içindeki bağlantıları kullanır. Karşılıklı SHOW START
gruplarını, script ile veri kopyalamayı ve bazı koşullu çıkışları listeler.
Komut hedefi tekil olduğunda bile Engine üzerindeki çalışma sonucu bilinmez.
Rapor ham komut metinleri içerebilir. Python tarafındaki karşılığı
`vizengine.davranis.davranis_analizi(model)` olup detaylı model gerektirir.

Python tarafında `read_via(dosya, scene=ad, details=True)["details"]` ile
scripts, plugins, tracks, actions, events ve warnings alanları gelir.
Komut satırında aynı veriler için `--detay` kullanılır. Bu çıktı script kaynakları
ve kurum içi bağlantı bilgileri içerebilir. Varsayılan tarama bunları kaydetmez.

Etiketler örnek arşivlerden çıkarıldı. Okunan zamanlar kanalın kendi zamanlarıdır.
Offset, alt director, script ve olayların etkisiyle oynatma süresi değişebilir.
Olay kodları ham olarak korunur. Her olay bir stop noktası sayılmaz.
Position kanalındaki sayıyı doğrudan XYZ koordinatı olarak kullanmayın.
İnceleme hiçbir script veya action çalıştırmaz.

## Ortak reji kuralları

**Uygulama → Klasör, sahne ve reji → Reji kuralları → JSON dosyasından yükle**
yoluyla [reji.ornek.json](reji.ornek.json) dosyasını seçebilirsiniz. Komut satırında
mevcut `vizapp.py` komutuna `--reji reji.ornek.json` ekleyin.

Üretici ayarları `kumanda.json` içindeki `reji` bölümüne kopyalar. Çalışan panel
kuralları derlenmiş C# dosyasından kullanır. Dosyayı değiştirirseniz güncellemede
yeniden seçin. [Profil seçimi ve ayarların açıklaması](REJI_KURALLARI.md).

## Kurulum

Gerekenler:

- Windows 10 / 11
- [Python 3.10+](https://www.python.org/downloads/) (kurulumda "Add python.exe to PATH" işaretli olsun)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Viz Artist / Viz Engine (sahneyi taramak için; yalnızca `.via` dosyasıyla çalışacaksanız gerekmez)
- İsteğe bağlı: [Claude Code](https://claude.com/claude-code) (uygulamayı Claude'a yazarak ürettirmek için)

Adımlar:

1. Bu depoyu indirin: **Code > Download ZIP** ile indirip açın, ya da:
   ```
   git clone <depo adresi>
   ```
2. Klasördeki **`kur.bat`** dosyasına çift tıklayın. Gereksinimleri denetler ve Claude için
   iş akışını (skill) kullanıcı klasörünüze kurar. Bir kez yapılır; klasörü taşırsanız yeniden çalıştırın.

Ek paket kurmak gerekmez.

## Kullanım

1. Viz Artist'te sahneyi açın. Stage ve Scene Tree'de **tüm dalları açın** (Expand All) ve
   sahneyi **kaydedin**. Kapalı dallar okunamaz.
2. **`viztools.bat`** dosyasına çift tıklayın. Tarayıcıda viztools açılır.
3. **1 Sahne** adımında **Sahneyi tara** düğmesine basın. (Engine kapalıysa bir `.via` dosyası da açılabilir.)
4. İsterseniz **2 Denetim** adımında sahnenin doğru kurulup kurulmadığına bakın, sonra **3 Uygulama** adımına geçin:
   - Üstteki şeride uygulama adını yazın. Sahnenin Graphic Hub yolu engine'den kendiliğinden okunur
     (yalnızca `.via` dosyasıyla çalışırken elle yazılır).
   - Ortadaki tuvalde uygulamanın paneli, üretilmeden önce görünür ve düzenlenir (aşağıda "Tasarımcı").
   - **Uygulamayı üret ve derle** düğmesine basın.
5. Bitince **Visual Studio'da aç**. Uygulama `C:\Users\<kullanıcı>\source\repos\` altındadır.

### Tasarımcı (uygulama üretilmeden önce)

**Uygulama** adımının ortasındaki tuval, üretilecek uygulamanın panelini birebir gösterir
(üreticinin Designer'a yazacağı yerleşimin aynı hesabı). Sağdaki panelde dört sekme vardır:

| Sekme | Ne yapılır |
|---|---|
| Düzenle | Tuvalde tıklanan kontrolün yazısı, konumu (X, Y), genişliği, yüksekliği; "Panelden kaldır", "Otomatik yerine döndür". Birden çok kontrol seçiliyken (Ctrl + tık) hizalama düğmeleri |
| Butonlar | Panelde hangi butonların çıkacağı; bir kalemin türünü (bant / kulakçık / özel buton / öğe) değiştirme, ana bandı seçme |
| Kelebekler | Kelebek klasörü, arşivden toplu alma, adıyla ekleme, eklenecek kelebeklerin seçimi |
| Sorular | Aracın tahmin yürüttüğü noktalar (seçenekli sorular) ve sahneye uygulanan öğrenilmiş ayarlar |

Tuvalde: sürükleyerek taşıma (VER butonu AL'ı ve kutusuyla birlikte gelir; Alt: yalnızca o kontrol),
mavi köşeden boyutlandırma, çift tıkla yazı değiştirme, Del ile kaldırma, ok tuşlarıyla 4 piksel
kaydırma, kenarlara yapışma (Shift: yapışmadan). Üstte **Geri al / Yinele** (Ctrl+Z / Ctrl+Y),
**Otomatik diz**, **Tam ekran** ve **KJ paneli / Kelebek penceresi** görünümü vardır.

Elle verilen konumlar ve yazılar plana (`kumanda.json`: `yerlesim`, `yazilar`) kaydedilir; üretici
uygulamayı bu değerlerle yazar ve uygulama güncellenirken geri yüklenir. Yalnızca sağdaki KUMANDA
paneli düzenlenir; KJ listesi, bölümler ve üst çubuk sabittir. Kelebek penceresi yalnızca gösterilir.

### Program klasöründen çok programlı reji uygulaması (.via arşivi)

Bir programın bütün reji sahnelerinden tek uygulama çıkarmak için:

1. Artist'te programın klasörünü (örneğin `/HT_SPOR_2025`) `.via` olarak dışa aktarın.
2. **1 Sahne** adımında arşivin yolunu yazıp **Program klasörünü aç**'a basın. Araç `REJI` klasörünü bulur ve alt
   klasörleri (KJ, KELEBEKLER, GRAFIKLER, CANLI_MAC_YAYIN, DRIFT ...) içlerindeki sahnelerle listeler.
3. Her klasörden kullanılacak sahneleri işaretleyin, **Seçilen sahneleri oku**'ya basın. Araç her sahneyi türüne ayırır:
   - **KJ sahnesi** her programın ana panelini belirler. Araç alt bandı tanınan sahneleri önerir. KJ adını taşıyan
     ancak bandı çözülemeyen sahneler için uyarı verir. Bunları grafik listesinden çıkarabilirsiniz.
   - **Kelebekler**: GRAFİK penceresinin KELEBEK sekmesi.
   - **Diğer sahneler**: GRAFİK penceresinde, klasörünün adını taşıyan sekme (GRAFIKLER, CANLI MAC YAYIN ...).
4. **Reji programları** altında ilk programa ad verin ve KJ seçin. **Program ekle** ile aynı KJ'yi farklı
   grafiklerle kullanabilir veya her programa ayrı KJ atayabilirsiniz. **Diğer KJ klasörlerini ekle** her
   klasörden bir sürüm önerir. Ortak grafik ve kelebekler paylaşılır, programa özel alt klasörler ayrılır.
   **Sahneleri seç** listesini kontrol edin. **Açılış yap** ilk paneli değiştirir.
5. **Bu sahnelerle devam et** → Denetim → Uygulama → **Üret ve derle**. Tasarımcı ve Sorular açılış programını
   düzenler. Diğer programların kumandası kendi taramasından ve sahne için saklanan yanıtlardan oluşturulur.
   Yeniden üretirken ek programların `scenes` altındaki JSON taramalarını saklayın.

**Çevrimdışı deneme** için [reji_prova.bat](reji_prova.bat) dosyasını açın. Bu kısayol kayıtlı `scenes/_proje`
taramalarını kullanır. Her KJ içeren klasörde numarası en yüksek olan tanınmış sürümü önerir. Program alt
klasörlerinin kendi grafikleri o programda, ortak grafik ve kelebekler aynı REJI ağacında açılır. Web'de seçtiğiniz
özel düzeni denemek için ürettiğiniz EXE'yi `/prova` ile çalıştırın. Üstteki mavi menüden programı değiştirin,
bir KJ verin, F7 ile alın ve **Komutları gör** düğmesine basın. Prova verileri kapanışta silinir.
Tüm örneklerin komut kontrolü için `python reji_prova.py --kontrol` kullanılabilir.

**Normal kullanımda** program değiştirmeden önce kaydedin, otomatik bağlantıları kapatın ve iki motorun
bağlantısını kesin. Program değişimi kendi başına AL veya sahne yükleme komutu göndermez. Tek programlı
uygulamanın verileri `ShowData` altında kalır. Birden fazla programda ad ve sahne yolundan türetilen
`ShowData/Programlar/<kimlik>` klasörleri kullanılır. Ad veya yol değişirse eski klasör korunur ve yeni
bir liste açılır. Önceki liste kendiliğinden taşınmaz.

Şablonun dayandığı iki projede de KJ ve grafik çıkışları, program seçimi ve kelebek paneli var. Haber
uygulamasında program seçimi KJ hedefini değiştiriyor. Spor uygulamasında ayrı maç ve kadro ekranları var,
bazı sekmeler kapalı. Bu şablon seçilen sahnelerden panel ve sekmeleri kurar. KJ ve GRAFİK-1 motorlarını
kullanır. Üçüncü motoru, haber akışı ve spor veri servislerini, özel program geçişlerini otomatik kurmaz.

Üretilen uygulamada **GRAFİK** butonu sekmeli bir pencere açar. Grafik sekmelerinde soldan sahne ve grafik seçilir
(PUAN DURUMU, MAÇ FİKSTÜR, İLK 11 ...), ortadaki tabloda yazı alanları doldurulur, **VER / AL / YAZILARI GÜNCELLE**
ile ikinci motora (GRAFİK-1) gönderilir. Girilen yazılar `grafik_data.json` dosyasında saklanır.

GRAFİK penceresinin görünümü canlı reji uygulamalarındaki Grafik penceresinden alınmıştır: yeşil başlık şeritli
kartlar, çizgisiz zebra listeler, VER yeşil (yayındayken kırmızı), AL gümüş, SIFIRLA sarı, pencere odaktayken kırmızı
çerçeve. Arşivde sahnenin kayıtlı önizleme resmi varsa sayfada **ÖNİZLEME** olarak gösterilir (kelebeklerde de).
viztools'ta **Uygulama** adımında tuvalin üstündeki **GRAFİK penceresi** görünümü bu pencereyi sekmeleriyle gösterir.

Engine'e hiçbir şey gönderilmez; her şey arşivden okunur. Arşivden yazı alanları, görünürlük ve hangi animasyonun
hangi container'ı oynattığı da çıkar; KJ sahnesi arşivden canlı taramayla aynı sonucu verir.

Sınırlar: grafik sekmeleri geneldir (yazı alanı + VER / AL); puan durumunu veritabanından dolduran, resim / logo
seçtiren ya da sayaç çalıştıran özel ekranlar yoktur. Bir grafikte en çok 60 yazı alanı gösterilir.

### Üst üste binen grafikler

Ekranda aynı yere gelen iki grafik varsa (örneğin logo ile CANLI etiketi, ya da bir grafik ile alt bant) bunu araca
söyleyin: **Uygulama** adımında tuvalde butona tıklayın, sağdaki **Düzenle** sekmesinde **Ekranda üst üste biniyorsa**
bölümünden çakıştığı grafikleri işaretleyin. Üretilen uygulamada biri verilirken öbürü ekrandaysa önce o alınır,
yarım saniye beklenir, sonra yenisi girer. İşaret iki yönlüdür: X için Y'yi işaretlemek, Y verilirken X'in alınmasını
da sağlar. "Alt bant" seçeneği hangi bant olursa olsun bandı kapsar.

### Sorular: araç tahmin etmez, sorar

Sahneden kesin okunamayan noktalarda araç bir tahmin yürütür ve bunu **Sorular** sekmesinde seçenekli bir soru olarak
gösterir (yeni uygulamada sekme kendiliğinden açılır):

- Ana (NORMAL) bant hangisi?
- Yazısı olmayan grafik ayrı VER / AL butonu mu, kulakçık mı, kullanılmıyor mu?
- Tek başına duran iki satırlı grafik alt bant mı, kendi butonu olan ayrı grafik mi?
- Tek satırlık grafiğin yazısı nereden verilsin: KJ listesi, kendi kutusu, İSİMLER listesi?
- Aynı bant için birden fazla aday varsa hangisi?

Tahmin doğruysa işaretli seçeneğe, değilse doğrusuna tıklayın. Yanıt `ogrenilen\<sahne adı>.json` dosyasına yazılır;
panel hemen yenilenir ve sahne yeniden tarandığında aynı soru bir daha sorulmaz. "Yanıtı sil" ile tahmine dönülür.
Komut satırında aynı iş: `python vizapp.py ... --yanit ana_bant=KJ_TEK oge:CORNER=kulakcik`.

### Sahne denetimi (tasarımcı için)

Sahne tarandıktan sonra **2 Denetim** adımı, sahnenin aracın tanıyacağı şekilde kurulup kurulmadığını gösterir:
aracın tanıdıkları (bantlar, kulakçıklar, yazılı ve yazısız grafikler) ve düzeltilmesi gerekenler (hata, uyarı, bilgi;
her birinin yanında çözümü). Sonuç "Hazır", "Çalışır, ama tahmin var" ya da "Eksik" olur.

Kuralların kendisi tasarımcıya verilecek belgededir: `SAHNE_KURALLARI.md` (sekmedeki "Kuralları aç"). Sahne bu
kurallarla kurulursa araç tahmin yürütmez ve reji Sorular sekmesinde yanıt vermek zorunda kalmaz.

Komut satırından: `python denetle.py scenes\AD\AD.json` ya da `python denetle.py --via sahne.via`. Rapor ayrıca
taramanın yanına `<AD>.denetim.md` olarak yazılır.

### Sahne değişince

Sahneyi yeniden tarayın, **Uygulama** adımında **Mevcut uygulamayı güncelle**'yi seçin.
Uygulamanın kayıtlı planı, elle yerleşimi ve yazıları tuvale gelir. Sahnede yeni çıkanlar
**Butonlar** sekmesinde "sahnede yeni", kalkanlar "sahnede yok" diye işaretlenir.
İstediklerinizi seçip **Uygulamayı güncelle ve derle** düğmesine basın.

### Kelebek eklemek

Kelebekler KJ sahnesinden ayrı sahnelerdir; uygulamada **KELEBEK** penceresinden, ikinci motorla
(GRAFİK-1) verilir. viztools Graphic Hub klasörünün içini okuyamaz; kelebekler şu üç yoldan
biriyle tanıtılır (**Uygulama** adımı, sağ panelde **Kelebekler**):

1. **Arşivden topluca:** Artist'te kelebek klasörünü tek bir `.via` olarak dışa aktarın
   (Masaüstü, İndirilenler ya da `samples` klasörüne koyun). Klasörün Graphic Hub yolunu
   kutuya yazın, arşivi seçip **Arşivdeki kelebekleri topluca al** deyin.
2. **Tek tek:** kelebek sahnesini Artist'te açıp **Sahneyi tara** deyin.
3. **Adıyla:** yalnızca Show TV adlandırmasını kullanan kelebekler için (`ISIM1`, `TITLE1`,
   `isimlik_bg_1`; pencere sayısı addaki `2LI` / `3LU`'dan). Adları yazıp **Adıyla ekle** deyin.
   Sahne taranmadığı için adlar farklıysa uygulama yanlış alana yazar; emin değilseniz 1 ya da 2.

Sonra listeden eklenecekleri işaretleyip üretin ya da güncelleyin. Aynı adlı sahne (ör.
`3LU_SAG_DSF`) her programda ayrı bir sahnedir; listede her kelebeğin tam yolu yazar, kaynak
süzgeciyle yalnızca o programın kelebeklerini gösterebilirsiniz.

### Claude ile

`kur.bat` çalıştırıldıysa Claude Code'da bu klasörü açıp şöyle yazmak yeterlidir:

> /SHOW_TV_2025/REJI/PROGRAM/KJ/KJ_SAHNESI sahnesinin reji uygulamasını yap, adı NTR Program olsun

> NTR Program'ın sahnesi değişti, güncelle

### Komut satırından

```
python vizapp.py --ad "NTR Program" --sahne /YOL/KJ_SAHNESI --hedef C:\Users\<kullanıcı>\source\repos\NTR_Program
python vizapp.py --sahne /YOL/KJ_SAHNESI --hedef <uygulama klasörü> --guncelle
python vizapp.py ... --kelebek /YOL/KELEBEK --kelebek-via kelebekler.via --kelebekler hepsi
```

## Panelde ne olur

| Bölüm | Açıklama |
|---|---|
| TEKLİ / ÇİFTLİ KJ VER, KJ AL (F7) | Ana butonlar. Yayındayken yeni yazı verilince grafik alınmadan değişir; çiftlide alt satır boşsa tekli verilir |
| BANT | Tek seçimli: NORMAL, YAS, SON DAKİKA, AZ SONRA ... Satır satır kurulmuş bantlar (üst ve alt satır ayrı animasyon) da desteklenir |
| KULAKÇIK | Bandın üstüne eklenen grafik: 4.5G, SKYPE, TELEFON ... Köşe etiketleri (SICAK, SON DAKİKA KÖŞE) de buradadır ve adı eşleşen bantla birlikte kendiliğinden seçilir |
| FON | Zemin / renk seçimi (dosya yolları sahneden okunamaz; `ogrenilen` klasöründen ya da plandan gelir) |
| İSİMLER listesi | İsim + ünvan; İSİM VER (F3), TELEFON VER (F2), AL (F4) buradan okur |
| Özel butonlar | İSİM, TELEFON, LOKASYON ... Banttan bağımsızdır, kendi AL'ı vardır; lokasyon gibi etiketlerin kendi yazı kutusu olur. Sosyal medya hesapları tek AL'ı paylaşır; fotoğraflı grafiklerde GÖZAT çıkar |
| Öğeler | Ayrı VER / AL: logo (yazılı olabilir, "KJ ile" verilebilir), kapak, ürün yerleştirme (süreli) ... |
| Logo listesi | Çok sayıda logo tek açılır listeden verilir (LOGO VER / AL); program logosu bantla birlikte girip çıkabilir |
| TÜMÜNÜ AL (F8) | Her şeyi alır; bandı, isim / telefonu ve logoyu duruma bakmadan gönderir |
| KELEBEK | Ayrı pencere: kelebek listesi, pencere başına isim + ünvan, VER / AL / GÜNCELLE |

AL butonları duruma bakmadan gönderir: uygulama yeniden açıldığında ekranda kalan grafik de alınabilir.
Buton yazısının sonundaki `(F3)` gibi tuş o butonun kısayoludur; Designer'da yazıyı değiştirmek yeter.

## Engine'siz doğrulama (döküm)

Araçta yapılan bir değişiklik, daha önce çalışan bir sahnenin uygulamasını bozdu mu? Engine açmadan görülür:

```
python dogrula.py                             bütün kayıtlı sahneler
python dogrula.py HT_SPOR_KJ_v5               yalnızca o sahne
python dogrula.py --ekle scenes\AD\AD.json    yeni sahneyi doğrulamaya ekle
python dogrula.py --onayla [AD]               şimdiki dökümü onaylı kopya yap
```

Her sahne için uygulama geçici bir klasöre üretilir, derlenir ve **döküm modunda** (`uygulama.exe /dokum cikti.txt`)
çalıştırılır. Bu modda uygulama hiçbir engine'e bağlanmaz ve hiçbir komut göndermez; sabit bir senaryoyu oynatır
(tekli, yeni yazı, çiftli, AL, bant geçişi, kulakçıklar, özel türler, öğeler, TÜMÜNÜ AL) ve her butonda engine'e
göndereceği komutları dosyaya yazar. Çıkan döküm `dogrulama\<AD>.dokum.txt` ile karşılaştırılır:

- `AYNI`: o sahnenin uygulaması eskisiyle aynı komutları gönderiyor.
- `FARK VAR`: hangi butonda hangi komutun değiştiği gösterilir. İstenen bir değişiklikse `--onayla`, değilse hata.

Döküm, uygulamanın ne **gönderdiğini** doğrular; sahnenin o komutla doğru göründüğünü değil. Bir dökümün gerçekten
"doğru" sayılması için o sahnenin uygulaması engine'de bir kez denenmiş olmalı. Şu an engine'de denenip onaylananlar:
HT_SPOR_KJ_v5 ve ShowHaber2016-2. Diğer beşi (2026_HT_KJ_V02, KJ_TUM_V7, KJ_TUM_V10, KJ_TUM_V13,
CUMARTESI_SURPRIZI_V2) şimdilik yalnızca "değişti mi" sorusunu yanıtlar; engine'de denendikçe kesinleşir.

`dogrulama\<AD>.tarama.json` taramanın sadeleştirilmiş kopyasıdır; IP içeren yazılar kayda girmez.

## Kurallar

- Yalnızca `127.0.0.1`. Araç başka adrese bağlanmaz; yazma komutları (SET, START, LOAD, SAVE ...) gönderilmeden reddedilir.
- Üretilen uygulama da geliştirmede yalnızca `127.0.0.1`'e bağlanır (`ShowData\IpList.txt`).
- Araç yalnızca kendi ürettiği uygulamaları (klasöründe `kumanda.json` olanları) günceller.
- viztools açıkken engine'e tek bir bağlantı tutar, kapanınca kapatır.
- Aynı anda tek viztools penceresi açılır. viztools açıkken kodu güncellenirse sayfanın üstünde
  "bu pencere eski kodla çalışıyor" uyarısı çıkar; pencereyi kapatıp `viztools.bat`'ı yeniden açın.

## Sahneye özel öğrenilmiş ayarlar

FON dosya yolları, logonun yazı alanı, buton adları gibi sahneden okunamayan bilgiler
`ogrenilen\<sahne adı>.json` dosyasında durur. Taranan sahnenin adı bu dosyalardan biriyle aynıysa
analiz onu kendiliğinden uygular; sahne yeniden taranıp sıfırdan üretildiğinde de aynı sonuç çıkar.
Şu an: `HT_SPOR_KJ_v5.json`, `2026_HT_KJ_V02.json`. Sahnenin adı değişirse dosya da yeniden adlandırılır.

## Henüz yok

- ROLL / sayfalı akışlar.
- Kelebekte kayıtlı listeler ve ekran yerleşimi önizlemesi.
- Sarı bant, yas modu gibi banda özel klip seçimleri.
- Yazı rengi ve görünürlük grupları; başka sahne ya da katman kullanan butonlar (separatör, imaj, tanıtım).
- Haber akışı (veritabanı). KJ ve isim listeleri dosyadan gelir.

Bunlar uygulamaya elle eklenir. Uygulamanın sahneyi nasıl sürdüğü ve canlı uygulamalardan
öğrenilen kurallar: `REJI_KALIPLARI.md`.

## Diğer belgeler

- [DEVIR.md](DEVIR.md): aracı ilk kez alan kişi için adım adım anlatım, klasör yapısı
- [skill/vizrt-reji/SKILL.md](skill/vizrt-reji/SKILL.md): Claude'un izlediği iş akışı
- Teknik ayrıntılar (tarama arayüzü, engine komutları, MCP) aşağıdadır.

---

# viztools: Viz Engine salt okunur tarama + sahne şablonu + MCP

Yerel Viz Engine'i (127.0.0.1:6100) **yalnızca okuyarak** tarar, sahnenin tree ve stage
yapısından insan için okunabilir bir şablon (.md) ve kod üretimi için JSON üretir.
Claude Code'a MCP sunucusu olarak bağlanınca Claude bu sorguları doğrudan yapar.

## Sahneden reji uygulaması

En kolayı: `viztools.bat` → **1 Sahne**: sahneyi tara → **2 Denetim** → **3 Uygulama**: seç, düzelt, **Üret ve derle**.
Sahne değişince aynı sekmede **Mevcut uygulamayı güncelle**. Komut satırından aynı iş:

```
python vizapp.py --ad "NTR Yeni Program" --sahne /YOL/KJ_SAHNESI --hedef C:\Users\<kullanici>\source\repos\NTR_Yeni_Program
python vizapp.py --sahne /YOL/KJ_SAHNESI --hedef <uygulama klasoru> --guncelle [--yeniden-planla]
```
Kurulum ve devir: `DEVIR.md`. Claude için iş akışı: `skill\vizrt-reji\SKILL.md` (`kur.bat` kurar).

## Salt okunur tarama istemcisi

- Yalnızca `127.0.0.1` adresine bağlanır. Diğer adresler reddedilir.
- Yalnızca fiili `GET`, `GET_*`, `IS_*` olan komutlar gönderilir. `SET`, `START`, `STOP`,
  `LOAD`, `SAVE`, `DELETE`, `SET_OBJECT` vb. hepsi gönderilmeden reddedilir.
- Graphic Hub'dan yol ile sahne çekme (`SCENE*/HT/...*TREE GET`) kapalıdır; yalnızca
  Artist'te / katmanda zaten yüklü sahne okunur. Veritabanına hiç dokunulmaz.

## Kurulum

```
python -m pip install "mcp>=2"
```

## Başlatma

Çift tıklayın: `viztools.bat` (yerel sunucuyu açar ve tarayıcıda arayüzü gösterir).
Ya da:

```
python vizscan_web.py
```

Arayüz http://127.0.0.1:8765 adresinde açılır; yalnızca bu bilgisayardan erişilir.
Solda kaynak kartları (canlı engine / .via), ortada aranabilir director ve container
ağacı, sağda seçilen öğenin komutları (tıklayınca panoya kopyalanır). Çıktılar
kartındaki düğmeler şablonu, C# dosyasını ve JSON'u açar. Eski Tkinter arayüzü
(`vizscan_ui.py`) de duruyor.

## Adım adım kullanım (arayüz ile)

1. Viz Artist'i açın, sahneyi yükleyin. Stage panelinde ve Scene Tree'de **tüm dalları açın**
   (sağ tık > Expand All), sahneyi **kaydedin**. Kapalı dallar engine'den okunamaz.
2. Arayüzü başlatın:

   ```
   python vizscan_ui.py
   ```

3. **Durum** düğmesi: engine'e bağlanıyor mu, hangi katmanda hangi sahne yüklü.
4. **Sahneyi Tara**: birkaç saniye sonra solda director'lar, sağda container ağacı dolar.
   Üstteki durum satırı kapalı director sayısını söyler; varsa Artist'te açıp kaydedin, tekrar tarayın.
5. **Ara** kutusuna isim yazın (örneğin `KJ_TEK_1`); iki tablo da filtrelenir.
6. Bir director'a tıklayın: altta START / CONTINUE / STOP komutları ve VizScript karşılığı
   görünür. Bir container'a tıklayın: TEXT SET / ACTIVE SET / POSITION SET komutları ve
   VizScript karşılığı görünür. **Çift tık** komut yolunu panoya kopyalar.
7. **Komut** kutusu: elle GET komutu yazıp **Gönder** ile cevabı görürsünüz. SET/START gibi
   yazma komutları gönderilmeden reddedilir; bu araç sahneyi hiçbir zaman değiştirmez.
8. **Şablonu Aç (.md)**: taramanın tam dokümanı (director tablosu, komutlar, container ağacı,
   VizScript iskeleti). Ekibe vereceğiniz dosya budur; `scenes/` klasöründe durur.

Arayüzde ayrıca: **Son açılanlar** menüsü (son 8 .via/sahne), sağ tık menüsü (yol, START,
TEXT SET, VizScript satırını kopyala), çift tık yolu kopyalar, **Tümünü aç / Kapat**,
Ctrl+F arama, **Kapalı director'ları kopyala** (Artist'te açılacak listeyi verir),
**VizScript kopyala** (iskeleti panoya), **C# sabitleri üret**. Pencere boyutu, katman ve
son klasör hatırlanır (`.viztools_ui.json`).

## C# sabitleri (uygulama kodu için)

Taramadan `scenes/<Sahne>.cs` üretilir: `Directors.KJ_IN`, `Containers.KJ_TEK_1_TEXT` gibi
yol sabitleri ve `DirectorStart(...)`, `SetText(...)`, `SetActive(...)` gibi komut metni
üreten yardımcılar. Dosyayı projeye ekleyip elle yazılmış `"...*STAGE*DIRECTOR*$X START"`
string'leri yerine sabitleri kullanırsınız; sahne değişince yeniden üretirsiniz, derleyici
kaybolan director'ı hemen gösterir. Aynı isimli öğeler tam yoldan adlandırılır, dosya
`dotnet build` ile doğrulandı.

```
python vizscan.py --details --csharp                      # canlı engine'den
python vizscan.py --via ht2026.via --scene 2026_HT_KJ_dev2 --csharp --namespace HT.Viz
```

Claude'da: `viz_scene_csharp` (canlı ya da via_path ile).

## .via dosyasından okuma (engine kapalıyken)

Artist'te Archive ile dışa aktarılmış `.via` dosyası engine olmadan okunur. Bir arşivde
onlarca sahne olabilir (ht2026.via: 52 sahne, 159 resim, 27 font); arayüz açınca sahne
listesi çıkar, filtreleyip birini seçersiniz. Komut satırında:

```
python vizscan.py --via C:\yol\ht2026.via                 # sahneleri listeler
python vizscan.py --via C:\yol\ht2026.via --scene 2026_HT_KJ_dev2
```

Claude'da `viz_via_scenes` ve `viz_via_dump`. Dosyadan **container ağacı, geometri/plugin
adları ve director hiyerarşisi** çıkar; 700 container'lık sahne 2 saniyede okunur.
Director'ların hangi kanalı oynattığı, aktiflik ve text değerleri .via biçiminden
çıkarılamaz; bunlar için canlı tarama gerekir.

Biçim resmi olarak belgelenmediği için okuyucu `samples/` altındaki örneklerden
çıkarıldı (`vizengine/via.py` başındaki açıklama): nesne verisi 51200 baytlık dilimlere
bölünür (her dilim `u16 sıra + u32 uzunluk` başlığı taşır), dilimler soyulunca ortaya
çıkan veri `u32 sıkıştırılmış + u32 açık uzunluk + zlib` parçalarından oluşur ve her
parça adler32 sağlamasıyla doğrulanır. HT_SPOR_KJ_v5 sahnesinde .via okuması canlı
taramayla **birebir** aynı sonucu verdi (316 container aynı sıra ve yollarla, 63 director).

## Komut satırından kullanım

Artist'te sahneyi açın, Scene Tree ve Stage panellerinde tüm dalları açıp (expand)
sahneyi kaydedin. Sonra:

```
python vizscan.py                 # MAIN_SCENE'i tarar -> scenes/<sahne>.md + .json
python vizscan.py --details       # her container'ın GEOM*TEXT değerini de okur
python vizscan.py --layer FRONT_SCENE
python vizscan.py --send "MAIN_SCENE*STAGE*DIRECTOR GET"
```

Kapalı (expand edilmemiş) director dalları engine cevabında görünmez; tarayıcı bunları
`UYARI:` satırıyla bildirir. Uyarı görürseniz Artist'te o dalı açıp kaydedin, tekrar tarayın.

## Engine çıktı formatı (gerçek engine'de doğrulandı)

- `TREE GET`: `{yol id isim [bayrak]}` düz liste. Sondaki sayı Artist ağacında dalın
  **açık/kapalı** olmasıdır, aktiflik DEĞİLDİR; yapraklarda yoktur. Aktiflik `*ACTIVE GET` ile okunur.
- `STAGE GET`: düz liste, hiyerarşi yoldan kurulur (`6`, `6/4`, `6/4/0`). Director ve
  CONTAINER satırlarında isimden sonraki ilk sayı **açık (1) / kapalı (0) / boş (-1)**; kapalıysa
  altındaki satırlar hiç gelmez. `-1` altı boş director'dır (açılacak bir şey yok), kapalı sayılmaz. Kapalı dallar şablonda "KAPALI (okunamadı)" olarak işaretlenir.
- Engine UTF-8 gönderir; Türkçe karakterler doğru çözülür.

## Şablon (.md) içinde ne var

- Director tablosu: isim, komut yolu (`$ust$alt`), hangi container/kanalları oynattığı
- Her director için hazır `START / CONTINUE / STOP / GOTO_TRIO` komutları
- Container ağacı: girintili, yanında `$isim$yolu`, #id, aktif/pasif, (details ile) text
- Her container için hazır `GEOM*TEXT SET` satırı
- VizScript iskeleti: tüm container ve director referansları `OnInit` içinde hazır

## Claude Code'a MCP olarak bağlama

Kalıcı bir klasöre taşıdıktan sonra (bu klasör silinirse sunucu da gider), kullanıcı
seviyesinde kaydedin ki her projede görünsün:

```
claude mcp add --scope user vizengine -- python "C:\TAM\YOL\viztools\viz_mcp_server.py"
```

Ya da proje köküne `.mcp.json` koyun (örnek: `mcp.example.json`). Ortam değişkenleri:
`VIZ_PORT` (varsayılan 6100), `VIZ_SCENES_DIR` (şablonların yazılacağı klasör).

Claude'un göreceği araçlar:

| Araç | Ne yapar |
|---|---|
| `viz_status` | Engine erişilebilir mi, on-air mi, katmanlarda ne yüklü |
| `viz_send` | Ham komut (yalnızca GET) |
| `viz_tree` | Container ağacı, `$isim$yolu` ve id'lerle |
| `viz_stage` | Director'lar, alt director'lar, animasyonlu container/kanallar, kapalı dal uyarısı |
| `viz_container` | Tek container'ın NAME / ACTIVE / TEXT / POSITION / ALPHA / IMAGE değerleri |
| `viz_scene_dump` | Tam tarama; .md şablonu ve .json'u yazar, şablonu döndürür |
| `viz_scene_json` | Sahne modelini JSON olarak verir (C# sabit üretimi vb. için) |

## Dosyalar

- `vizengine/analiz.py`: sahneden bant, kulakçık, özel tür, öğe çıkarımı
- `vizengine/kelebek.py`: kelebek sahnesi tanıma, arşivden toplu içe alma
- `vizengine/uretec.py`: C# üretici; `vizengine/uygulama.py`: üretim akışı ve plan onarımı
- `vizapp.py`, `vizuret.py`: sahneden / plandan üretim (komut satırı)
- `sablon/winforms/`: uygulama şablonu (sahneden bağımsız kod)
- `ogrenilen/`: sahneye özel, canlı uygulamalardan öğrenilmiş ayarlar
- `REJI_KALIPLARI.md`: canlı uygulamalardan öğrenilen reji ve kelebek kuralları
- `vizengine/client.py`: TCP istemci ve salt okunur komut filtresi
- `vizengine/parse.py`: `TREE GET` ve `STAGE GET` çözümleyicileri
- `vizengine/template.py`: sahne modeli, Markdown şablon, dosya yazma
- `vizscan.py`: komut satırı aracı
- `viztools.bat`: çift tıkla başlat (web arayüzü)
- `vizscan_web.py` + `web/`: web arayüzü (yerel sunucu, 127.0.0.1:8765)
- `vizscan_ui.py`: eski tek pencereli arayüz (Tkinter)
- `vizengine/via.py`: .via arşiv okuyucu
- `vizengine/gen_csharp.py`: C# sabit sınıfı üretici
- `samples/`: örnek .via dosyaları
- `viz_mcp_server.py`: MCP sunucusu (stdio)
- `scenes/<Sahne>/`: her sahnenin çıktıları kendi klasöründe: `<Sahne>.md` (şablon),
  `<Sahne>.json` (model), `<Sahne>.cs` (C# sabitleri)
