# viztools

Viz Engine KJ sahnesinden C# WinForms reji kumanda uygulamasi ureten arac.
Tasarimci icin sahne adlandirma kurallari: `SAHNE_KURALLARI.md`; sahnenin bunlara uyup uymadigi: `python denetle.py TARAMA.json`.
Is akisi, kavramlar ve kurallar: `skill/vizrt-reji/SKILL.md` (kur.bat bunu kullanicinin
Claude klasorune de kurar). Insan icin anlatim: `DEVIR.md`.

Canli uygulamalardan ogrenilen reji ve kelebek kurallari: `REJI_KALIPLARI.md`. Sahneye ozel ogrenilmis ayarlar
(FON, logo yazisi) ve rejinin sorulara verdigi yanitlar (`yanitlar`): `ogrenilen\<sahne adi>.json`; analiz kendiliginden uygular.
Analizin tahmin yuruttugu noktalar `kararlar` listesindedir: tahmini sessizce kabul etme, kullaniciya sor ve yaniti
`vizapp.py --yanit KIMLIK=DEGER` ile kaydet.

Kullanici "X sahnesinin reji uygulamasini yap" ya da "sahne degisti, guncelle" derse
SKILL.md'deki akisi izle. Skill kurulu degilse once `python kur.py` calistirmasini oner.

Program klasorunden tam uygulama (KJ + kelebek + grafik sekmeleri) yalnizca `.via` arsivinden okunur: `vizengine/proje.py`,
`vizengine/grafik.py`, sablon `GrafikForm.cs`. Engine'den klasor / sahne yukleyerek okuma kapali.

## Kurallar
- Yalnizca 127.0.0.1. Baska IP'ye baglanma; sahne scriptlerindeki yayin PC IP'lerine bir sey basma.
- Viz sahnelerine ve veritabanlarina (Graphic Hub dahil) yazma; viztools yalnizca GET gonderir, bunu gevsetme.
- Kullanicinin mevcut, canli projelerine dokunma; yalnizca viztools ile uretilmis (kumanda.json olan) uygulamalari guncelle.
- Uretilen uygulamayi kendiliginden calistirma; dogrulama `dotnet build` ve `python dogrula.py` ile.
  Tek istisna dokum modu (`<uygulama>.exe /dokum cikti.txt`, dogrula.py bunu kullanir): hicbir yere baglanmaz,
  hicbir komut gondermez. Bu garantiyi (REBase/Vizrt.cs: Connect ve SendPack) gevsetme.
- Reji mantigina (sablon/winforms, analiz.py, uretec.py) dokunduktan sonra `python dogrula.py` calistir;
  FARK VAR cikarsa farki oku, istenen degisiklikse `--onayla`, degilse duzelt.
- Commit/push yalnizca kullanici isterse.
