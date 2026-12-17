# Transition Logic analizi

**Prova** ekranında **Transition Logic** listesini açın. Satırda giriş (IN), aynı grafiğe yeni içerik verme (INTRA), çıkış (OUT), veri alanı ve eşlemenin dayanağı bulunur. Kartı seçince o anda açık grafiğe göre beklenen sırayı görürsünüz. Gerçekte hesaplanan adımlar komut dökümündedir. Belirsiz eşlemeleri **Uygulama → Sorular** üzerinden değiştirebilirsiniz.

## Hangi bilgiler çıkarılıyor?

- Aynı dalda `dir_in_X / dir_intra_X / dir_out_X`, `in_X / intra_X / out_X`, `X_IN / X_INTRA / X_OUT` ve `X$IN / X$INTRA / X$OUT` eşlenir. Tekrarlanan yollar ve eksik eşler uyarı üretir. `dir_in_X` ve `dir_out_X` kendi başlarına bir giriş ve çıkış çifti oluşturur.
- Doğrulanmış arşivde scriptin kopyaladığı tek metin kaynağı varsa öncelik alır. Diğer ipuçları animasyon hedefleri ve alan adlarıdır. Aynı dalda ortak kullanıma uygun tek bir KJ alanı varsa araç onu önerir. Birden çok adayda operatör seçimi beklenir.
- Birincil bant ailesi ortak dal ve aynı veri alanları üzerinden seçilir. Ayrı alanlı grafikler bağımsız kalabilir. Aynı bant ekrandaysa güncellemede INTRA oynar. Tür değişiminde önceki OUT ve bekleme tamamlanınca yeni içerik ve IN gönderilir.
- Bir giriş scripti başka bir OUT'u doğrudan tetikliyorsa araç bu geçişi sorar. Operatör onayından sonra yalnızca belirtilen yönde ek OUT atlanır. Ters yöndeki davranış bağımsızdır.

## Şablon 19 ile prova

1. **Sahne → Önceki taramalar → ShowHaber2016-2 → Prova** yolunu izleyin. HABER için bir metin yazıp **VER** seçin.
2. Metni değiştirin. **SADECE VERİ** ile yazı ve bağlı görünürlük alanlarını güncelleyin. **TEKRAR VER** ile INTRA'yı deneyin. **VER / GÜNCELLE** kapalı karta VER, açık karta veri güncellemesi uygular. WinForms'ta bant ve özel grafiklerin VER düğmesine sağ tıklayın.
3. SON DAKİKA kartına geçin. **Açık bandın metnini al** uyumlu alanları taslağa kopyalar. VER'e basınca komut sırasını kontrol edin.
4. **Uygulama → Sorular** altında INTRA geri sarmayı etkinleştirirseniz aynı banda tekrar VER sırasında simülasyon konumuna 750 yazın. Beklenen sıra geri sarma, 750 ms bekleme, yeni metin ve giriş animasyonudur. Yerel provada konum açık sahneden okunur.
5. CANLI / YER'i verip alın. CANLI ve YER ayrı izlenir. CANLI açıksa ikinci kez başlatılmaz. AL ikisini de CANLI'dan başlayarak kapatır.

Veri güncellemesi açık kartın yuvasını korur. Satır türü değişecekse VER kullanın. Satırları farklı director'larla yönetilen bantlar, kelebekler ve sayfa kartları kendi akışlarını kullanır.

## Ayarlar

Örnekteki `akis` nesnesi sahnenin `ogrenilen` dosyasına veya reji kurallarına eklenebilir. Director yolları örnektir. Başka sahneye taşımadan önce kendi yollarınızla değiştirin.

```json
{
  "akis": {
    "gecis_yonetimi": true,
    "animasyon_kilidi": true,
    "alan_uyumu": false,
    "intra_geri": false,
    "katman_yonetimi": true,
    "sahne_sifirla": true,
    "son_grafikte_bosalt": false,
    "director_ms": { "$dir_out_baslik": 850 },
    "iliskiler": {
      "birlikte_ver": [["ozel:YER", "oge:canli"]],
      "birlikte_al": [["ozel:YER", "oge:canli"]],
      "gerekli": [["ozel:SKOR", "oge:mac"]],
      "cakisir": [["ozel:SKOR", "ozel:YER"]],
      "ortuk": [["bant:", "bant:OZET"]]
    },
    "kartlar": {
      "ozel:YER": { "ek_giris_once": true, "ek_cikis_once": true, "zorunlu_alanlar": [0] },
      "ozel:AKIS": { "kendiliginden": true, "cikissiz_yenile": true }
    }
  }
}
```

`director_ms` milisaniye cinsindendir. Ayrıntılı tarama ve yerel provadaki **Engine’i kontrol et** işlemi süreleri okuyabilir. Katman yönetimli WinForms işlem sırasında ilgili director'ların sürelerini sorgular. Ölçüm yoksa kayıtlı süreler kullanılır. Geçiş yönetiminde süre bulunamazsa açıkça tanımlanmış `gecis_ms` dışında bekleme eklenmez.

- Araç sabit alanlı kartların yazı ve görsel yollarını veri tipiyle birlikte karşılaştırır. Farklı yayın alanlarında aynı hedefe yazan kartları çakışma olarak işler. Aynı alandaki uyumlu bantların OUT göndermeden geçişi için `alan_uyumu` seçilebilir. Yalnız belirli bir yönde doğrudan geçiş için `dogrudan` çiftlerini kullanın. `ortuk` önceki grafiği sahnenin kapattığını belirtir.
- İlişkilerde ilk kart işlemi başlatır. `birlikte_ver` veri istemeyen bir eşlikçiyi açar. `birlikte_al` açık eşlikçiyi kapatır. `gerekli` hedef zaten açık değilse işlemi engeller. `cakisir` iki yönde işler. Zorunlu alan numaraları sıfırdan başlar.
- `intra_geri` açıkken konum pozitifse `CONTINUE REVERSE` ardından bekleme uygulanır. Yeni veri yazılır ve IN yeniden oynar. Sıfır konumda geri sarma atlanır. Gerçek konum okunamazsa gönderim durur.

- `animasyon_kilidi` açıkken ölçülmüş animasyonlar sırasında yeni komut engellenir. Geçiş yönetimi eşzamanlı çıkışların en uzun süresini bekler. Ölçüm aralığı 0–60 saniye, ölçüme bağlı geçiş beklemesi en fazla 5 saniyedir.
- `intra_once_ms` yoksa önce metin yazılır. Tanımlanırsa INTRA oynatılır ve belirtilen beklemenin ardından metin yazılır.
- `kendiliginden` işaretli grafiğin giriş süresi biliniyorsa süre dolunca durumu ek OUT olmadan temizlenir. Bitiş bilinmiyorsa aktif kalır. `cikissiz_yenile` aynı kartın yeniden verilmesinde ara OUT'u kaldırır.
- `logo_once` ana logoyu kulakçıktan önce işler. `ek_giris_once` ek girişleri ana girişten önce oynatır. `bant_logosu` bağımsız grafiğe ana logoyu ekler.

## Show Haber örneği

Kayıtlı `ShowHaber2016-2` taramasında 24 çift ve 5 etkin INTRA bulunur. HABER, SİYAH HABER, SON DAKİKA, ÖZEL HABER ve SICAK HABER aynı yazı alanını kullanır. Sahneye ait isimler, AZ SONRA eşlemesi ve CANLI / YER sırası [yerel ayarlarda](ogrenilen/ShowHaber2016-2.json) tutulur.

`show_reji` Vizrt kodu referans alındı. Kurulu sistemin DB ayarları, gerçek parametre listeleri ve eklenti bağları bilinmiyor. Vizrt Toggle eklentisi ve tüm alt sahne ilişkileri yalnızca adlardan doğrulanamaz.

## Katman ve hata davranışı

Web provası yalnız açık sahneyle çalışır. Sahne yüklemez veya boşaltmaz. Üretilen WinForms'ta `katman_yonetimi` açıkken ana KJ katmanı 127.0.0.1 üzerinden kontrol edilir. İlk VER boş katmana sahneyi yükleyebilir. Başka sahne açıksa işlem durur. `sahne_sifirla` ilk VER'deki SHOW ve START adımlarını yönetir. `son_grafikte_bosalt` açıkken son çıkıştan sonra STAGE STOP ve SET_OBJECT gönderilir. Bu seçenek varsayılan olarak kapalıdır.

Komutlar beklemelerde ayrı paketlere bölünür. Yanıt sıra numaraları doğrulanır. Kısmen uygulanmış paket geri alınamaz. Taşıma hatasından sonra otomatik tekrar yapılmaz. Sahneyi kontrol edip yeniden bağlanın.
