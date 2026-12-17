# Ortak reji kuralları

Şablon 19 ile [director geçişleri](TRANSITION_LOGIC.md), kartlar arasındaki bağımlılıklar, animasyonsuz veri güncelleme ve isteğe bağlı katman temizliği desteklenir.

Birden çok sahneye aynı [temel ayarları](reji.ornek.json) veya [haber profilini](reji.haber.json) verebilirsiniz. Kütüphane bantları, özel türleri, eşlik eden grafikleri ve sayfalı grafikleri yönetir. Kelebek ve ticker kendi akışlarını kullanır.

## Kullanım

1. Uygulama sekmesinden **Klasör, sahne ve reji** bölümünü açın.
2. **Reji kuralları → JSON dosyasından yükle** seçeneğini kullanın. Yeni dosya o uygulamanın önceki reji ayarlarının tamamının yerini alır.
3. Uygulamayı üretin. Aynı dosyayı başka bir sahnede tekrar seçebilirsiniz.
4. Mevcut uygulamayı güncellerken dosya seçmezseniz kaydedilen kurallar korunur. **Şablon varsayılanlarına dön** seçeneği özel kuralları kaldırır.

Komut satırındaki karşılığı `vizapp.py` için `--reji reji.ornek.json` seçeneğidir. Kural dosyasının içeriği doğrudan `kumanda.json` içindeki `reji` alanının değeridir. Kural dosyasını ayrıca bir `reji` anahtarıyla sarmalamayın.

Üretici ayarları `KjTipleri.Sahne.cs` içine yazar. Prova ve WinForms aynı `RejiMotoru.cs` ve `RejiDavranisi.cs` dosyalarını kullanır. Şablon 17 ile WinForms için `Main.Motor.cs` eklenir. Eski şablonların değişen mantık dosyaları güncellemede .yedek olarak saklanır. Mevcut uygulamalar kayıtlı reji ve sayfa seçimlerini korur. Yeniden üretirken **Sahnenin güncel kurallarını ve sayfalarını al** seçeneği her iki bölümü açık sahnenin ayarlarıyla değiştirir. Önceden özelleştirdiğiniz planları ve kodu kontrol edin.

## Başka sahnede haber akışı

Önce Prova içindeki **Özel reji kuralları** alanında `reji.haber.json` seçin. Bu profilde beklemeler, yuva hafızası, ayraç, resim ve yazıların sırası, RGB rengi ve 1500 ms basış sınırı tanımlıdır. Kullanılacak logo, konum, ürün ve diğer grafiklerin kimliklerini kendi sahnenizden seçin.

Kalıcı kullanmak için `ogrenilen/<sahne adı>.json` dosyasına aşağıdaki alanları ekleyin. Bu örnekteki kimlikleri sahnenizdeki karşılıklarıyla değiştirin. Dosyanın diğer alanlarını ve operatör yanıtlarını koruyun.

```json
{
  "reji_profili": "haber",
  "akis": {
    "bant_oncesi": ["oge:duyuru"],
    "f7": ["oge:logo", "ozel:ISIM"],
    "tum": ["bant", "oge:logo", "ozel:ISIM", "ozel:KONUM"],
    "kartlar": {
      "oge:duyuru": { "zorla_al": true, "sonra_ms": 300 },
      "oge:logo": { "ikinci_basista_al": true, "temizle": ["(PT)"] },
      "ozel:KONUM": { "ikinci_basista_al": true }
    },
    "kestirmeler": [
      { "oge": "logo", "metin": "SON DURUM", "fon": "KIRMIZI" }
    ]
  }
}
```

Sahneyi yeniden açın. Profilin üzerine sahneye ait `akis` ayarları uygulanır. Ayrıca bir özel reji dosyası seçerseniz birleştirilmiş kuralların tamamını değiştirirsiniz. Eklediğiniz öğe için `oto_al_sn` otomatik çıkış süresini, `bandi_al` yayındaki bandın önce alınmasını belirler. Kestirme için tek metin alanı olan bir öğe ve fon tablosunda kayıtlı bir seçenek gerekir.

Kartlarda öncelik sırası genelden özele doğru `profil:isim`, `ozel`, `ozel:ISIM`, `tur:ISIM` şeklindedir. `renk` üç adet 0–255 RGB değeri alır. `renk_yollari` belirtilmezse yazılan metinler renklendirilir. `ilk_cikis` tek OUT, `geciste_ilk_cikis` yalnız tür değişiminde tek OUT kullanır. `adaylar` listesine alınan kartlar operatör onayına kadar panel dışında kalır. F6 için bantta veya çiftli kartta bulunan `alt_cikis` hedefi sahnede doğrulanmalıdır.

Sayfalı grafik için `sayfa_baglari` altında grafik koduyla `sahne`, `motor` (reji veya grafik), `metin_grup`, `resim_grup` ve `alanlar` seçilebilir. Bir sayfa kendi fonunu kullanıyorsa `fon_ayarlari` listesine `{"tip":"imageclip","yol":"$ArkaPlan","degerler":{"*":"ornek.vbn"}}` biçiminde kayıt ekleyin. Dış sahnenin gerçek hedeflerini ve dosya yollarını kontrol edin. Eşleme yoksa araç dış sahneye kendiliğinden fon komutu eklemez.

## Öncelik

Şablon ayarları üzerine sırasıyla `varsayilan`, seçilen profil ve varsa tür koduna özel değerler uygulanır. Yalnızca verdiğiniz anahtarlar değişir. Bir türe tek profil atanır. Aşağıdaki sıra önce gelen eşleşmenin önceliğini gösterir.

| Profil | Seçim ölçütü |
|---|---|
| satirli | Üst ve alt satırları ayrı türlerden gelen bandın üst veya alt türü |
| resimli | Resim alanı tanımlanmış tür |
| bant_ortak | Tekli ve çiftli için aynı tür kullanılıyor ve alt metin alanı var |
| bant_tek | Tekli bant türü |
| bant_cift | Ayrı çiftli bant türü |
| isim | Kaynağı isim listesi olan özel tür |
| ozel | Diğer metinli türler |

Örneğin tek ve çift satırda ayrı director'ları olan bir sahnede `bant_cift` profilini sabit tutmak için şu dosya yeterlidir.

```json
{
  "profiller": {
    "bant_cift": { "yuva_dondur": false }
  }
}
```

Yalnızca belirli bir türün farklı davranması gerekiyorsa isteğe bağlı `turler` bölümünü kullanın. Örneğin `"turler": { "SUNUCU": { "gecis_ms": 350 } }` ancak planda SUNUCU kodlu bir tür varsa kabul edilir. Başka sahnelerde aynen kullanmak istediğiniz dosyalarda tür kodu belirtmeyin.

## Ayarlar

| Ayar | Varsayılan | Etki |
|---|---|---|
| yuva_dondur | true | Yeni içerikte mevcut ek yuvaları sırayla kullanır. false ilk yuvada kalır. Yeni yuva oluşturmaz. AL için tanımlı çıkışlar korunur. |
| tekrari_atla | true | Aynı türde metin ve görsel yolu değişmediyse VER komutlarını tekrar göndermez. |
| bos_altta_tekli | true | Çiftli VER'de alt metin boşsa varsa tekli türü kullanır. Karar ilk seçilen türün profilinden gelir. |
| ayiraci_yonet | true | Tanımlı ayıracı alt metin boşken gizler. false görünürlüğe dokunmaz. |
| liste_ilerlet | true | Liste üzerinden VER işleminde, tekrar atlandığında da sonraki satıra geçer. |
| tiklama_ms | 600 | Aynı alan için peş peşe VER isteklerinin en kısa aralığı. |
| gecis_ms | Bant 700, özel 400 | Aynı alanda başka türe geçerken çıkışlar farklıysa OUT sonrası bekleme. Ortak çıkışta doğrudan giriş yapılır. |
| yenileme_ms | 600 | Özel türde aktif yuva dönüşümü ve değişim animasyonu yoksa aynı türü yeniden verirken OUT sonrası bekleme. |
| resim_ms | 250 | Görsel gönderildikten sonra giriş öncesi bekleme. |
| satir_ms | 1000 | Satır bazlı bantta üst ve alt satır arasındaki bekleme. |

Süreler 0–60000 arası tam sayıdır. Sıfır beklemeyi kaldırır. Çıkış gerekiyorsa yine gönderilir. Bilinmeyen profil, alan, tür kodu veya geçersiz değerle üretim durur. Süreler arşivden ölçülmüş değerler değildir. Yeni bir profilin yayın öncesinde test edilmesi gerekir.
