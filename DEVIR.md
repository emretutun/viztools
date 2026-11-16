# Devir: sahneden reji uygulamasi

Bu belge viztools'u ilk kez alan kisi icindir. Bu sohbet ya da ilk kuran kisi olmasa da
her sey bu klasorle calisir. Claude'un bilmesi gerekenler `skill\vizrt-reji\SKILL.md`'dedir.

## Ne yapar

Viz Artist'te acik bir KJ sahnesine (yalnizca okuyarak) bakar, icindeki director ve
container'lardan reji kumandasini cikarir ve C# WinForms (.NET 8) cozumunu yazip derler.
Sahne degisince ayni uygulamayi gunceller; rejinin kararlari ve elle yapilan eklemeler korunur.

## Kurulum (bir kez)

1. Gerekenler: Python 3.10+, .NET 8 SDK, git, Claude Code (kendi aboneliginiz).
2. viztools klasorunu bilgisayara kopyalayin (orn. Masaustu).
3. `kur.bat`'a cift tiklayin. Skill kullanicinin Claude klasorune kurulur.
   Claude'un engine'i dogrudan sorgulamasi da istenirse: `kur.bat --mcp`.

## Kullanim (uygulama ile, en kolayi)

1. Viz Artist'te sahneyi acin. Stage ve Scene Tree'de tum dallari acin (Expand All), kaydedin.
2. `viztools.bat`'a cift tiklayin. Tarayicida viztools acilir.
3. **1 Sahne** adiminda **Sahneyi tara** (engine acikken), ya da `.via` dosyasi / onceki tarama secin.
4. Ustteki adimlardan **3 Uygulama**'ya gecin (**2 Denetim** sahnenin dogru kurulup kurulmadigini gosterir). Ustte uretim seridi, ortada tasarim tuvali, sagda duzenleme paneli vardir.
   - Yeni: seride uygulama adini yazin. Sahnenin Graphic Hub yolu engine'den kendiliginden okunur
     (yalnizca .via dosyasiyla calisirken elle yazilir).
   - Tuval, uretilecek uygulamanin panelini gosterir. Bir kontrole tiklayin; sagdaki **Duzenle** sekmesinden yazisini,
     yerini ve boyutunu degistirin, ya da surukleyin / mavi koseden boyutlandirin / cift tiklayip yazisini degistirin.
   - **Butonlar** sekmesinde panelde ne cikacagini secin: bantlar, kulakciklar, ozel butonlar, ogeler. Bir kalemi
     kulakcik / oge (ya da bant / ozel buton) olarak degistirebilirsiniz.
   - Yanlis bir sey yaparsaniz **Geri al** (Ctrl+Z). **Otomatik diz** elle verdiginiz butun konum ve yazilari siler.
   - **Uygulamayi uret ve derle**. Bitince "Visual Studio'da ac".
5. Sahne degisince: sahneyi yeniden tarayin, **Mevcut uygulamayi guncelle**'yi secin.
   Planin kalemleri, elle yerlesim ve yazilar tuvale gelir; sahnede yeni cikanlar Butonlar sekmesinde "sahnede yeni",
   kalkanlar "sahnede yok" diye isaretlenir. Istediklerinizi secip **Uygulamayi guncelle ve derle**.
   Elle eklenen kod ve butonlar korunur.

viztools acikken ikinci bir viztools penceresi acilmaz. Kodu guncellendiyse sayfanin ustunde kirmizi uyari cikar:
siyah pencereyi kapatip `viztools.bat`'i yeniden acin.

## Kullanim (Claude ile)

1. Viz Artist'te sahneyi acin. Stage ve Scene Tree'de tum dallari acin (Expand All), kaydedin.
2. Claude Code'a yazin, ornek:
   > /SHOW_TV_2025/REJI/YENI/KJ/KJ_TUM_V1 sahnesinin reji uygulamasini yap, adi NTR Yeni Program olsun
3. Claude sahneyi tarar, uygulamayi `source\repos\NTR_Yeni_Program`'a uretir ve derler.
   Analizin emin olamadigi noktalari (hangisi kulakcik, hangisi ayri buton...) size sorar.
4. Sahne degisince:
   > NTR Yeni Program'in sahnesi degisti, guncelle

## Kullanim (Claude olmadan)

```
python vizapp.py --ad "NTR Yeni Program" --sahne /YOL/KJ_SAHNESI --hedef C:\Users\<kullanici>\source\repos\NTR_Yeni_Program
python vizapp.py --sahne /YOL/KJ_SAHNESI --hedef <uygulama klasoru> --guncelle
```
Kararlar `<uygulama>\kumanda.json`'dadir. Elle duzeltip:
```
python vizuret.py --plan <uygulama>\kumanda.json --hedef <uygulama> --guncelle --arayuz --derle
```

## Kurallar

- Yalnizca 127.0.0.1. viztools sahneye, engine'e ve veritabanina yazmaz; yalnizca GET gonderir.
- Uretilen uygulama da gelistirmede yalnizca 127.0.0.1'e baglanir (`ShowData\IpList.txt`).
  Yayin bilgisayarlarinin IP'lerini ekleme karari rejinindir.
- Canli projelere (NTR Show, NTR HT, NTR HTSPOR, MCR HTSPOR, TickerControl HTS) dokunulmaz.

## Klasorler

| Yol | Ne |
|---|---|
| `viztools.bat` / `vizscan_web.py` | Arayuz: uc adim (Sahne, Denetim, Uygulama) + Sahne agaci |
| `vizapp.py` | Ayni isin tek komutlu hali |
| `vizuret.py` | Plandan (kumanda.json) uretim / guncelleme |
| `vizscan.py` | Sahne tarama (komut satiri) |
| `vizengine\uygulama.py` | Arayuz ve vizapp'in ortak uretim akisi |
| `vizengine\analiz.py` | Sahneden bant, kulakcik, ozel tur, oge cikarimi |
| `vizengine\kelebek.py` | Kelebek sahnesi tanima, arsivden toplu ice alma |
| `REJI_KALIPLARI.md` | Canli uygulamalardan ogrenilen reji ve kelebek kurallari |
| `vizengine\uretec.py` | C# uretici; panel yerlesimi ve arayuzdeki onizlemenin hesabi |
| `web\` | Arayuz: tarama, tasarimci (`uyg.js`), stil |
| `sablon\winforms\` | Uygulama sablonu (sahneden bagimsiz kod) |
| `skill\vizrt-reji\` | Claude'un is akisi ve kurallari |
| `ogrenilen\` | Sahneye ozel, canli uygulamalardan ogrenilmis ayarlar (FON, logo yazisi); analiz kendiliginden uygular |
| `SAHNE_KURALLARI.md` | Tasarimci icin sahne adlandirma kurallari |
| `denetle.py` / `vizengine\denetim.py` | Sahne denetimi: sahne kurallara uyuyor mu |
| `dogrula.py` / `dogrulama\` | Engine'siz dogrulama: sahne basina tarama kopyasi ve onayli komut dokumu |
| `scenes\` | Taramalar ve analiz raporlari (makineye ozel) |

## Kelebek eklemek

Kelebekler KJ sahnesinden ayri sahnelerdir ve uygulamada KELEBEK penceresinden, ikinci motorla (GRAFIK-1) verilir.
viztools Graphic Hub klasorunun icini okuyamaz ("Kelebek klasoru" kutusu yalnizca sahne yolunu kurar); kelebekler
**Uygulama** adiminda, sag paneldeki **Kelebekler** sekmesinden uc yoldan biriyle tanitilir:

1. **Arsivden topluca (10+ sahne icin):** Artist'te kelebek klasorunu tek bir `.via` olarak disa aktarin; Masaustu'ne,
   Indirilenler'e ya da `samples` klasorune koyun. Klasorun Graphic Hub yolunu kutuya yazin, arsivi secip
   **Arsivdeki kelebekleri topluca al** deyin. Yol taramayla birlikte kaydedilir.
2. **Tek tek:** kelebek sahnesini Artist'te acip **Sahneyi tara** deyin (yol engine'den okunur).
3. **Adiyla:** yalnizca Show TV adlandirmasini kullanan kelebekler icin (`ISIM1`, `TITLE1`, `isimlik_bg_1`; pencere sayisi
   addaki `2LI` / `3LU`'dan). Adlari yazip **Adiyla ekle** deyin. Sahne taranmaz; adlar farkliysa uygulama yanlis alana
   yazar ve engine "invalid container name" der. Emin degilseniz 1 ya da 2.

Sonra KJ sahnesi yukluyken listeden eklenecekleri isaretleyip uretin ya da guncelleyin.
- Ayni adli sahne (`3LU_SAG_DSF`) her programda ayri bir sahnedir. Listede her kelebegin tam yolu ve kaynagi yazar;
  kaynak suzgeciyle yalnizca o programin kelebeklerini gosterin.
- Bir kelebek sahnesi degisirse yeniden tarayin (ya da arsivi yeniden alin) ve uygulamayi guncelleyin.
- Komut satirinda: `python vizapp.py ... --kelebek /YOL/KELEBEK --kelebek-via dosya.via --kelebekler hepsi`.
- Tuvalin ustundeki **Kelebek penceresi** gorunumu, uygulamadaki KELEBEK penceresini gosterir (listeden bir kelebege
  tiklayinca pencere sayisi ona gore degisir); yalnizca gosterir, duzenlenmez.

## Program klasorunden tam uygulama (arsiv)

`vizengineia.py` arsivden artik sunlari da cikarir (canli taramayla karsilastirilarak cozuldu):
yazi geometrisi ve metni (etiket 056e), container aktifligi (0301), animasyon kanallari (02b1 kanal adi, 02c0 director
sira yolu "0/3/1") ve arsivin sonundaki Graphic Hub klasor tablosu (`sahne_klasorleri`, `read_via(path, ad, klasor)`).
Iki KJ sahnesinde (HT_SPOR_KJ_v5, 2026_HT_KJ_V02) arsivden gelen analiz canli taramayla aynidir.

`vizengine\proje.py`: `arsiv_ozeti` (REJI kokleri + klasorler), `sahneleri_oku` (tur: kj / kelebek / grafik; taramalar
`scenes\_proje\` altina). KJ sayilma kurali: bandi olan ve ADINDA KJ gecen sahne; KJ klasorundeki diger sahneler grafiktir. Adinda KJ gecen
sahne hic yoksa bandi olan sahneler (`kj_aday`) ana panel adayi olarak sunulur.
`vizengine\grafik.py`: `grafik_analiz` (giris + cikis cifti olan her grup bir grafik; yazi alanlari = grubun
director'larinin oynattigi yazili container'lar; cift yoksa sahnenin tamami tek grafik), `sahne_cs`.
Plan: `grafikler[]` {anahtar, etiket, sahne, klasor (sekme adi), tarama, gruplar[{ad, etiket, giris, cikis, alanlar[]}]}.

Sablon: `GrafikForm.cs` (GRAFIK penceresi: TabControl; KELEBEK sekmesine KelebekForm gomulur, her klasor icin bir
`GrafikSayfasi`), `GrafikTipleri.cs`; uretilen `GrafikTipleri.Sahne.cs`. Ana penceredeki buton grafik varsa GRAFIK
adini alir. Grafikler GRAFIK-1 motorunda `GrafikTipleri.Katman` (MAIN) katmaninda oynar; ayni katmanda baska grafik
varsa once o alinir. Dokum senaryosu her grafik sahnesinin ilk iki grafigini oynatir ("GRAFIK ..." adimlari).

Onizleme resmi: Graphic Hub sahnenin kayitli kucuk resmini arsive koyar (IconLarge 640x360 JPEG); `via.sahne_resmi`
cikarir, `proje.sahneleri_oku` taramanin yanina `.jpg` yazar (5 KB'tan kucukse duz siyah sayilir, alinmaz), kalemde
`resim`. Uretici resmi uygulamaya `ShowData\onizleme\` altina kopyalar (`uretec._onizleme_resimleri`, kalemde `_resim`).
GRAFIK penceresinin tasarimi canli uygulamalardan alindi (`GrafikForm.cs` basindaki aciklama). Pencerenin gercek
goruntusunu almak icin dokum modu `VIZTOOLS_GORUNTU=1` ortam degiskeniyle calistirilir: her sekme
`<dokum>.grafik-N.png` olarak yazilir (ekranda gosterilmez, hicbir yere baglanmaz).
Tasarimcida GRAFIK penceresi onizlemesi: `uyg.js` grafikPencereBoya / grafikSayfaBoya.

Arayuz: 1 Sahne adiminda "Program klasorunu ac" (`webpp.js`: projeAc / projeOku / projeUygula); secim
`UYG.proje` ile Uygulama adimina tasinir (`uyg.js`: projeEkleri).

## Ust uste binen grafikler

`ozeller[]` / `ogeler[].cakisir`: kimlik listesi (`"bant"`, `"ozel:KOD"`, `"oge:anahtar"`). Uretici bunlari
`KjTipleri.Cakismalar` ciftlerine cevirir (`uretec.cakismalar`; plandan cikmis kaleme isaret eden cift dusulur).
Sablonda `CakisanlariAl(kimlik)` her VER'den once calisir: ciftin obur ucu ekrandaysa alir (bant: KJ AL, ozel: alanin
AL'i, oge: OgeAl), sonra `CakismaBeklemeMs` (500) beklenir. Arayuzde Duzenle sekmesinde "Ekranda ust uste biniyorsa".
Dokum senaryosu her cift icin iki yonu de oynatir ("UST USTE ..." adimlari). Sahneye ozel kalici olmasi icin
`ogrenilen\<sahne>.json` icinde `ogeler` / `ozeller` altina `cakisir` yazilabilir.

## Sorular (arac tahmin etmez, sorar)

Analiz emin olamadigi noktalari `kararlar` listesine yazar (analiz.py icindeki `karar(...)` cagrilari): ana bant,
yazisiz grafigin turu (ayri buton / kulakcik / kullanilmiyor), tek basina iki satirli grafik (bant / ayri grafik),
tek satirlik grafigin yazi kaynagi, ayni bant icin birden fazla aday. Arayuzde "Sorular" sekmesinde secenekli kart
olarak gorunur; komut satirinda `vizapp.py --yanit KIMLIK=DEGER`.

Yanit `ogrenilen\<sahne adi>.json` icindeki `yanitlar`a yazilir (`yanit_kaydet`) ve o sahnenin her analizinde
uygulanir. Yeni bir tahmin noktasi eklerken sessiz bir `if` yerine `karar(kimlik, konu, soru, secenekler, tahmin)`
kullan: tahmin ayni kalir, reji duzeltebilir, yanit saklanir.

## Sahne denetimi ve sahne kurallari (tasarimci icin)

`SAHNE_KURALLARI.md`: sahnenin, arac tahmin yurutmeden taniyacagi sekilde nasil adlandirilacagi. Tasarimciya verilir.
`vizengine\denetim.py` (`denetle`, `rapor_md`): taramayi ve analizi bu kurallara gore denetler; arayuzde "Denetim" adimi,
komut satirinda `python denetle.py TARAMA.json` (ya da `--via`). Sonuc: hazir / tahminli / eksik.

Uyari sayilanlar: tekil olmayan yazi alani, ikiden fazla yazi alani, cikisi olmayan giris, adina gore yazili ama
yazi alani bulunamayan grafik, resmi bulunamayan fotolu grafik, ve analizin `guven="dusuk"` isaretledigi kararlar.
`guven="yuksek"` kararlar adlandirma kuralindan geldigi icin uyari degildir.

analiz.py'ye yeni bir tanima kurali eklenince SAHNE_KURALLARI.md'ye de yaz; yoksa tasarimci kurali bilemez.

## Engine'siz dogrulama (dokum)

Aracta yapilan bir degisiklik, calisan bir sahnenin uygulamasini bozdu mu? Engine acmadan gorulur:

    python dogrula.py                             butun kayitli sahneler
    python dogrula.py HT_SPOR_KJ_v5               yalnizca o sahne
    python dogrula.py --ekle scenes\AD\AD.json    yeni sahneyi dogrulamaya ekle
    python dogrula.py --onayla [AD]               simdiki dokumu onayli kopya yap

Her sahne icin uygulama gecici klasore uretilir, derlenir ve dokum modunda (`uygulama.exe /dokum cikti.txt`)
calistirilir. Bu modda uygulama hicbir engine'e baglanmaz, hicbir komut gondermez (REBase/Vizrt.cs: Connect false
doner, SendPack komutu listeye yazar); sabit senaryoyu oynatir (Main.Kj.cs: DokumCalistirAsync) ve her butonda
gonderecegi komutlari dosyaya yazar. Sonuc `dogrulama\<AD>.dokum.txt` ile karsilastirilir: AYNI ya da FARK VAR.
Fark istenen bir degisiklikse `--onayla`, degilse hatadir.

Dokum uygulamanin ne GONDERDIGINI dogrular, sahnenin dogru gorundugunu degil. Engine'de denenip onaylananlar:
HT_SPOR_KJ_v5, ShowHaber2016-2. Digerleri (2026_HT_KJ_V02, KJ_TUM_V7/V10/V13, CUMARTESI_SURPRIZI_V2) simdilik
yalnizca degisikligi yakalar; engine'de denendikce kesinlesir.

Senaryoya yeni bir davranis eklenince (yeni buton turu vb.) DokumCalistirAsync'e adim ekle, yoksa dokum onu gormez.

## Guncellemede plan onarimi

Eski surumle uretilmis bir uygulama guncellenirken plan yeni kurallara tasinir: cikislar, yuvalar, isim listesi,
kisayollar analizden tamamlanir. Plan sahneyle celisiyorsa (satir bazli bandi iki ayri bant sanmis eski plan gibi)
kalemler analizden yeniden kurulur ve bu raporda yazar. Kumanda mantigi dosyalari (`Main.Kj.cs`, `KjTipleri.cs`,
`VizrtExt.cs`, `KelebekForm.cs`, `KelebekTipleri.cs`) sablon surumu degisince yenilenir; eskileri `.yedek` olarak kalir.

## Uygulama sahneyi nasil surer

Kurallar canli uygulamalarin (NTR Show, NTR HT, NTR HTSPOR, MCR HTS, TickerControl HTS) kodu okunarak
cikarildi: `REJI_KALIPLARI.md`. Ozet: KJ AL ortak cikisi oynatir, yazi degisince yuvalar arasinda gecilir,
isim/telefon/lokasyon banttan bagimsizdir ve kendi AL butonlari vardir. Isim ve telefon yazisi paneldeki
ISIMLER listesinden, lokasyon kendi kutusundan verilir. Zemin rengi (FON), yazili logo, fotografli telefon
ve kisayol tuslari `kumanda.json`'dan ayarlanir.

## Henuz yok

- ROLL / sayfali akislar.
- Kelebekte kayitli listeler ve ekran yerlesimi onizlemesi.
- Sari bant, yas modu gibi banda ozel klip secimleri.
- Yazi rengi ve gorunurluk gruplari; baska sahne ya da katman kullanan butonlar (separator, imaj, tanitim).
- Haber akisi (veritabani). KJ ve isim listeleri dosyadan gelir.
Bunlar uygulamaya elle eklenir; ayrintisi `REJI_KALIPLARI.md`'de.
