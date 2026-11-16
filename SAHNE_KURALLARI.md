# Sahne kuralları (tasarımcı için)

viztools bir KJ sahnesini tarar ve reji kumanda uygulamasını kendisi üretir. Bunu director ve container **adlarına**
bakarak yapar. Sahne aşağıdaki kurallarla kurulursa araç hiçbir şeyi tahmin etmez, reji hiçbir soru yanıtlamaz ve
uygulama ilk üretimde doğru çıkar.

Bir sahnenin kurallara uyup uymadığını görmek için: viztools'ta sahneyi tarayın ve **Sahne denetimi** sekmesine
bakın. Komut satırından: `python denetle.py scenes\AD\AD.json` ya da `python denetle.py --via sahne.via`.
Denetim sahneye hiçbir şey göndermez.

Sonuç üç türlüdür:

| Sonuç | Anlamı |
|---|---|
| Hazır | Araç sahneyi tahmin yürütmeden tanıyor. |
| Çalışır, ama tahmin var | Uygulama üretilir; uyarılar düzeltilmezse reji Sorular sekmesinde yanıt vermek zorunda kalır. |
| Eksik | Hatalar düzeltilmeden uygulama eksik ya da yanlış çıkar. |

## 1. Genel

- Director ve container adlarında yalnızca `A-Z`, `0-9` ve `_` kullanın. Boşluk ve Türkçe karakter (Ç Ğ İ Ö Ş Ü) olmasın.
- Sahneyi kaydetmeden önce Stage panelinde bütün director dallarını **açık** bırakın. Kapalı kaydedilen dalın içi okunamaz.
- Yazı yazılacak container'ların adı sahnede **tekil** olsun. Aynı ad iki yerde geçerse uygulama ilk bulduğuna yazar.
- Bir grafikte en çok iki yazı alanı olsun (üst satır, alt satır).

## 2. Her grafik: bir giriş, bir çıkış

Reji panelindeki her buton bir giriş ve bir çıkış director'ına karşılık gelir. Dört yazımdan biri kullanılır; bir
sahnede tek yazımı tutturun.

| Yazım | Giriş | Çıkış |
|---|---|---|
| Kardeş director'lar | `KJ_TEK` | `KJ_TEK_OUT` |
| Kardeş director'lar | `TELEFON_IN` | `TELEFON_OUT` |
| Alt director'lar | `KJ_TEK$IN` | `KJ_TEK$OUT` |
| Geçişli sahne | `dir_in_haberkj` | `dir_out_haberkj` (yazı değişimi: `dir_intra_haberkj`) |

Çıkışı olmayan giriş (ya da girişi olmayan çıkış) uygulamaya alınmaz. `IN` yerine `GIRIS`, `OUT` yerine `CIKIS`
de yazılabilir.

Yazı alanı: giriş director'ının **animasyon uyguladığı** container'lardan yazısı olanlar grafiğin yazı alanıdır.
Adında `UST` geçen üst satır, `ALT` geçen alt satır sayılır. Geçişli sahnede yazı alanı adından bulunur:
`dir_in_spikerkj` için `edt_txt_spiker`.

## 3. Alt bant (TEKLİ / ÇİFTLİ KJ VER)

- Tek satırlı grafiğin adında `TEK`, iki satırlının adında `CIFT` geçsin: `KJ_TEK`, `KJ_CIFT`.
- **Ana bant**: adında yalnızca `TEK` / `CIFT` / `KJ` geçen çift ana (NORMAL) banttır.
- **Diğer bantlar**: aynı çifte ayırt edici bir ad ekleyin: `SARI_TEK` + `SARI_CIFT`, `SON_DAKIKA_TEK_KJ` + `SON_DAKIKA_CIFT_KJ`.
  Ad, panelde bandın etiketi olur (SARI, SON DAKİKA).
- Bir bandın tek bir tekli ve tek bir çiftli grafiği olsun.
- **Ortak çıkış**: bandın hepsini birden alan director varsa adı `KJ_FULL_OUT` ya da `GENEL_KJ_OUT` olsun
  (`FULL`, `GENEL`, `TUM`, `HEPSI`, `ALL` + `_OUT`). KJ AL bunu oynatır; tekli ile çiftli arasında geçiş çıkış yapmadan olur.
- **İki yuva**: yazı değişirken biri çıkıp öbürü giren grafikler `X_1`, `X_2` diye adlandırılır (`KJ_TEK_1`, `KJ_TEK_2`).
- **Satır satır kurulan bant**: üst ve alt satır ayrı giriyorsa aynı director grubunun altında `UST_...` ve `ALT_...`
  çifti ile alt satırı alan `ALT_..._OUT` bulunsun (`UST_KJ_DEGIS_1`, `ALT_KJ_DEGIS_1`, `ALT_KJ_OUT`).

## 4. Kulakçık (bantla birlikte girip çıkan köşe etiketi)

Yazısı olmayan ve bandın üstüne eklenen grafik kulakçıktır. Kulakçık olması için adı şunlardan biri olsun:

- Bilinen etiketler: `AZ_SONRA`, `SON_DAKIKA`, `SON_DURUM`, `SICAK` / `SICAK_HABER` / `SICAK_GELISME`, `OZEL_HABER`,
  `FLAS`, `BIRAZDAN` (başında `KJ_`, sonunda `_DSF`, `_KOSE` olabilir).
- Bir banda bağlıysa o bandın adı + `_KOSE`: `SON_DAKIKA` bandı için `SON_DAKIKA_KOSE`. Bant seçilince kulakçık da seçilir.

Bu adları taşımayan yazısız grafik (logo, kapak, saat) kendi **VER / AL** butonunu alır.

## 5. İsim, telefon ve diğer yazılı grafikler

Bant olmayan yazılı grafik kendi VER / AL butonunu alır. Yazısının nereden geleceği adından anlaşılır:

| Adında geçen | Yazı nereden verilir |
|---|---|
| `ISIM`, `ISIMLIK`, `TELEFON`, `TEL`, `KONUK`, `TITR` | İSİMLER listesinden (isim + ünvan) |
| `LOKASYON`, `KONUM`, `SEHIR`, `YER`, `CANLI`, `ETIKET` | Butonun üstündeki kendi yazı kutusundan |
| hiçbiri | KJ listesinde seçili satırdan (araç tahmin eder, rejiye sorar) |

- İsim ve telefon aynı yeri paylaşır: biri girerken öbürü çıkar. Giriş director'ı yazı container'ına animasyon
  uygulamıyorsa yazı alanları adından bulunur: `ISIMLIK_KJ` + `TITR_KJ`, telefon için `TEL_ISIMLIK_KJ` + `TEL_TITR_KJ`.
- İsim ile ünvan arasındaki çizginin container adı `AYIRAC` (ya da `CIZGI`, `SEPARATOR`) olsun; ünvan boşken gizlenir.
- **Fotoğraflı grafik**: adında `FOTO` geçsin (`TELEFON_FOTOLU`). Resmin konduğu container'ın adı `FOTO`, `RESIM` ya da
  `..._IMAGE_SEC` olsun; panelde GÖZAT çıkar. Yazı alanları `FOTOLU_...` adını taşısın.
- **Tek satırlık etiket**: yazı container'ı `<ad>_text` diye adlandırılırsa adından bulunur (`yer_text`, `instagram_text`).
- **Sosyal medya**: hesaplar `SOSYAL_MEDYA` grubunun altında, platform adıyla durur (`INSTAGRAM`, `TWITTER`, `X`,
  `YOUTUBE`, `FACEBOOK`, `WHATSAPP`, `TIKTOK`, `TELEGRAM`). Panelde tek AL'ı paylaşırlar.
- **Yazılı logo**: logo yazısının container adında `LOGO` ve `TEXT` geçsin (`LOGO_TEXT`, `logo_text`).

## 6. Henüz desteklenmeyenler

- Sayfa sayfa ilerleyen grafikler (ROLL, FLOT, DUA): uygulamaya alınmaz, sonradan elle eklenir.
- Giriş ve çıkış dışındaki ara animasyonlar (LOOP, GECIS) oynatılmaz.
- İkiden fazla yazı alanı olan grafik: yalnızca ilk ikisine yazılır.

## 7. Kısa örnek

Kurallara uyan küçük bir sahnenin Stage ağacı:

```
KJ
  KJ_TEK_1        KJ_TEK_2        KJ_CIFT_1       KJ_CIFT_2
  SARI_TEK        SARI_TEK_OUT    SARI_CIFT       SARI_CIFT_OUT
  KJ_FULL_OUT
SON_DAKIKA_KOSE   SON_DAKIKA_KOSE_OUT
ISIMLIK_IN        ISIMLIK_OUT
TELEFON_IN        TELEFON_OUT
TELEFON_FOTOLU_IN TELEFON_FOTOLU_OUT
LOKASYON          LOKASYON_OUT
PROGRAM_LOGO      PROGRAM_LOGO_OUT
```

Araç bundan şunu üretir: NORMAL ve SARI bantları (TEKLİ / ÇİFTLİ, yuva geçişli, KJ AL ortak çıkışla), SON DAKİKA
kulakçığı, İSİM / TELEFON / FOTOLU TEL butonları (İSİMLER listesinden, F3 / F2 / F4), kendi yazı kutusuyla LOKASYON
ve VER / AL'lı PROGRAM LOGO.
