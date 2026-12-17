/* Prova oturumu bu sekmeye aittir. Sunucuya resim gönderilmez. */
const PR = { sonuc: null, model: null, secim: null, taslak: new Map(), birlikte: new Map(), olay: [], reji: null, mesgul: false };

function provaKart(id) {
  return PR.sonuc.kartlar.find(k => k.id === id);
}

function gecisKart(k) {
  const r = PR.sonuc, alan = $("#pGecis");
  const d = r.transition?.aileler.find(x => x.giris === k.giris);
  alan.hidden = !d;
  if (!d) return;
  const eski = r.aktif.find(x => provaKart(x.id)?.alan === k.alan);
  const once = eski && provaKart(eski.id);
  let sira = "İlk VER → " + d.giris;
  if (once?.id === k.id) {
    sira = d.etkin ? "Yeni metin → " + d.degisim : "Giriş → " + d.giris;
    if (d.etkin && k.intra_once_ms != null)
      sira = d.degisim + " → " + k.intra_once_ms + " ms → Yeni metin";
    if (k.geri) sira = "INTRA konumu → Gerekirse geri sar → Yeni metin → " + d.giris;
  } else if (once) {
    const ms = r.director_ms?.[once.cikis];
    const bag = tur => r.iliskiler?.[tur]?.some(([a,b]) => a === once.id && b === k.id);
    const ortuk = bag("ortuk") || r.ortuk_cikis?.some(([a,b]) => a === once.giris && b === k.giris);
    sira = ortuk ? "Önceki grafiği sahne kapatır → " + d.giris :
      bag("dogrudan") ? "Ortak veri → doğrudan geçiş" :
      once.cikis === d.cikis ? "Ortak çıkış → " + d.giris :
      once.cikis + " → " + (ms == null ? k.gecis_ms + " ms (plan)" : Math.min(5000,ms) + " ms") + " → " + d.giris;
  }
  const ortak = (r.alan_analizi || []).filter(x => x.kartlar.includes(k.id)).map(x =>
    (provaKart(x.kartlar.find(id => id !== k.id))?.etiket || "") + (x.uyumlu ? " (uyumlu)" : " (kısmi)"));
  const baglar = Object.entries(r.iliskiler || {}).flatMap(([tur, ciftler]) =>
    ciftler.filter(([a]) => a === k.id).map(([,b]) => tur.replaceAll("_"," ") + " → " + provaKart(b)?.etiket));
  alan.textContent = sira + "\nAL → " + d.cikis + (d.bagli.length ? "\nEşlik edenler · " + d.bagli.join(", ") : "")
    + (ortak.length ? "\nOrtak alan · " + ortak.join(", ") : "") + (baglar.length ? "\n" + baglar.join("\n") : "")
    + (k.kendiliginden ? "\nSahne kendi çıkışını yapar." : "");
}

function gecisListe(r) {
  const analiz = r.transition, liste = $("#pGecisListe");
  $("#pGecisler").hidden = !analiz;
  liste.replaceChildren();
  if (!analiz) return;
  const tum = analiz.aileler;
  $("#pGecisBaslik").textContent = "Transition Logic · " + tum.length + " giriş / çıkış çifti · " +
    tum.filter(x => x.etkin).length + " etkin INTRA";
  const uyari = [...analiz.uyarilar];
  if (tum.some(d => d.bant && r.director_ms?.[d.cikis] == null))
    uyari.push("Eksik END_TIME değerleri için plandaki bekleme süresi kullanılır.");
  $("#pGecisUyari").textContent = uyari.join(" ");
  for (const d of tum) {
    const satir = el("div", "pSatir"), ms = r.director_ms?.[d.cikis];
    satir.append(el("b",null,d.kod + (d.bant ? " · Bant" : "")),
      el("div","mono",[d.giris, d.degisim, d.cikis].filter(Boolean).join(" → ")),
      el("div","muted small",[d.alan, d.dayanak, d.degisim && !d.etkin ? "INTRA eşlemesi eksik" : "",
        ms == null ? "OUT süresi bilinmiyor" : "OUT " + ms + " ms"].filter(Boolean).join(" · ")));
    liste.appendChild(satir);
  }
}

function provaSec(id) {
  PR.secim = id;
  const k = provaKart(id);
  $("#pBaslik").textContent = k ? k.etiket : "Giriş ve çıkışı eşleşen grafik yok";
  $("#pYol").textContent = k ? [k.giris, k.gecis, k.cikis].filter(Boolean).join(" → ") : "Denetim ekranında eksikleri inceleyin.";
  $("#pForm").hidden = !k;
  $("#pAlan").replaceChildren();
  $("#pBirlikte").replaceChildren();
  if (!k) { $("#pGecis").hidden = true; return; }
  gecisKart(k);
  $("#pKartlar").querySelectorAll("button").forEach(b => b.setAttribute("aria-pressed", String(b.dataset.id === id)));
  const acik = PR.sonuc.aktif.find(a => a.id === id);
  const kaynak = PR.sonuc.aktif.find(a => a.id !== id && a.id.startsWith("bant:") &&
    id.startsWith("bant:") && a.deger.length === k.alanlar.length &&
    PR.sonuc.alan_analizi?.some(x => x.uyumlu && x.kartlar.includes(a.id) && x.kartlar.includes(id)));
  $("#pKopyala").hidden = !kaynak;
  $("#pKopyala").onclick = () => {
    if (kaynak) { PR.taslak.set(id, [...kaynak.deger]); provaSec(id); }
  };
  $("#pKonumKutu").hidden = !k.geri || !acik || !!PR.canli;
  $("#pGuncelle").hidden = $("#pVerGuncelle").hidden = !k.guncelle;
  $("#pVer").textContent = acik ? (k.ac_kapa ? "VER · KAPAT" : k.gecis ? "SONRAKİ SAYFA" : "GÜNCELLE") : "VER";
  $("#pSureEtiket").hidden = !k.oto;
  $("#pRota").hidden = !!PR.canli || !k.sayfa?.sahne;
  $("#pHedef").textContent = k.sayfa?.sahne ? "Dış sahne · " + k.sayfa.sahne + " · Hedefler yerel KJ arşivinde doğrulanmaz." : "";
  $("#pMotor").value = acik?.motor || k.sayfa?.motor || "reji";
  $("#pModEtiket").hidden = !k.sayfa?.resim_grup;
  $("#pMod").value = acik?.mod || "resim";
  $("#pMotor").disabled = $("#pMod").disabled = !!acik;
  const uygun = !PR.canli || (k.sayfa?.sahne || "") === PR.bag.dis;
  $("#pVer").disabled = !uygun;
  if (acik && k.guncelle && !k.ac_kapa) $("#pVer").textContent = "TEKRAR VER";
  $("#pGuncelle").disabled = !uygun || !acik;
  $("#pVerGuncelle").disabled = !uygun;
  if (!uygun) $("#pYol").textContent = "Bu kart farklı sahne kullanıyor. Simülasyona dönüp bu kartı seçin ve Engine’i tekrar kontrol edin.";
  $("#pAl").disabled = !uygun || (!acik && !k.zorla_al);
  const deger = PR.taslak.get(id) || k.alanlar.map(() => "");
  PR.taslak.set(id, deger);
  k.alanlar.forEach((ad, i) => {
    const etiket = el("label", null, ad);
    const input = el("input");
    input.type = "text"; input.maxLength = 512; input.value = deger[i];
    input.oninput = () => { deger[i] = input.value; };
    etiket.appendChild(input);
    $("#pAlan").appendChild(etiket);
  });
  $("#pMod").onchange = () => {
    if ($("#pModEtiket").hidden) return;
    Array.from($("#pAlan").children).forEach((label,i) => {
      const tip = k.sayfa.tipler[i];
      label.hidden = tip !== "baslik" && tip !== $("#pMod").value;
      label.children[0].disabled = tip === "baslik" && !!acik;
    });
  };
  $("#pMod").onchange();
  if (id.startsWith("bant:")) {
    for (const o of PR.sonuc.kartlar.filter(x => x.kj_ile != null)) {
      const label = el("label"), kutu = el("input");
      kutu.type = "checkbox";
      kutu.checked = PR.birlikte.get(o.id) ?? o.kj_ile;
      kutu.onchange = () => PR.birlikte.set(o.id, kutu.checked);
      label.append(kutu, el("span", null, "KJ ile · " + o.etiket));
      $("#pBirlikte").appendChild(label);
    }
  }
}

function provaMetni(i) {
  const o = PR.olay[i];
  const ad = ({tum:"TÜMÜNÜ AL",f7:"F7 · ÇIKIŞ",alt:"ALT SATIRI AL",bekle:"BEKLE",kestirme:o.id})[o.islem]
    || provaKart(o.id).etiket + " · " + ({al:"AL",guncelle:"SADECE VERİ",ver_guncelle:"VER / GÜNCELLE"}[o.islem] || "VER");
  const not = PR.sonuc.notlar?.[i];
  return (i + 1) + ". " + ad + " · +" + (o.ms ?? 2000) + " ms\n" +
    (PR.sonuc.adimlar[i].join("\n") || "Değişiklik yok.") + (not ? "\n" + not : "");
}

function provaFiltrele() {
  const sade = s => s.toLocaleLowerCase("tr").replaceAll("ı","i").replace(/\s/g,"");
  const ara = sade($("#pAra").value || "");
  let adet = 0;
  for (const b of $("#pKartlar").querySelectorAll("button")) {
    b.hidden = !sade(b.textContent).includes(ara);
    if (!b.hidden) adet++;
  }
  $("#pBulunamadi").hidden = !ara || adet > 0;
}

function provaCiz() {
  const r = PR.sonuc;
  $("#pAd").textContent = r.sahne + " · Reji provası";
  $("#pKuralDurum").textContent = PR.reji ? "Özel kurallar etkin" : "Sahne önerileri etkin";
  $("#pKartlar").replaceChildren();
  $("#pFonEtiket").hidden = !r.fonlar?.length;
  $("#pFon").replaceChildren();
  for (const x of r.fonlar || []) $("#pFon").appendChild(el("option",null,x));
  $("#pFon").value = r.fon || "";
  $("#pKestirme").replaceChildren();
  for (const x of r.kestirmeler || []) {
    const b = el("button","btn",x.metin);
    b.title = "Seçilen ana bant metni varsa birlikte ver · " + x.fon;
    b.onclick = () => provaIslem({islem:"kestirme",id:x.metin,deger:[...(PR.taslak.get("bant:") || [])]});
    $("#pKestirme").appendChild(b);
  }
  $("#pAlt").hidden = !r.alt_cikis;
  $("#pF7").hidden = !r.kartlar.some(k => k.id.startsWith("bant:"));
  $("#pZaman").hidden = PR.canli || r.zaman == null;
  $("#pSaat").textContent = "Prova saati · " + ((r.zaman||0)/1000).toFixed(2) + " sn";
  for (const k of r.kartlar) {
    const b = el("button", "btn", k.etiket);
    b.dataset.id = k.id;
    b.onclick = () => provaSec(k.id);
    if (r.aktif.some(a => a.id === k.id)) b.classList.add("acik");
    $("#pKartlar").appendChild(b);
  }
  $("#pAra").oninput = provaFiltrele;
  provaFiltrele();
  gecisListe(r);
  provaSec(provaKart(PR.secim) ? PR.secim : r.kartlar[0]?.id);
  $("#pAktif").replaceChildren();
  if (!r.aktif.length) $("#pAktif").textContent = "Prova ekranı boş.";
  r.aktif.forEach(a => {
    const satir = el("div", "pSatir");
    satir.append(el("b", null, a.etiket + " · Yuva " + (a.yuva + 1)), el("div", null, a.deger.filter(Boolean).join(" / ")));
    if (a.bitis != null) satir.append(el("div", "muted", (provaKart(a.id)?.kendiliginden ? "Kendiliğinden biter" : "Otomatik AL") + " · " + ((a.bitis-r.zaman)/1000).toFixed(2) + " sn kaldı"));
    $("#pAktif").appendChild(satir);
  });
  const dis = PR.canli && !!PR.bag.dis;
  $("#pTum").disabled = !r.kartlar.length || !!dis;
  $("#pKestirme").hidden = !!dis;
  $("#pF7").disabled = $("#pAlt").disabled = !!dis;
  $("#pKaydet").disabled = !PR.olay.length;
  $("#pGeri").disabled = !!PR.canli || !PR.olay.length;
  $("#pTemiz").disabled = $("#pKural").disabled = $("#pOto").disabled = !!PR.canli;
  $("#pLog").replaceChildren();
  if (!PR.olay.length) $("#pLog").textContent = "Bir grafik seçin ve VER’e basın.";
  for (let i = PR.olay.length - 1; i >= 0; --i) $("#pLog").appendChild(el("div", null, provaMetni(i)));
  $("#pLog").scrollTop = 0;
  const o = r.kanit;
  $("#pOzet").textContent = "Davranışlar ve dayanakları" + (o.komut ? " · " + (o.durum.tekil || 0) + " / " + o.komut + " komut tek hedefe çözüldü" : " · Ayrıntılı komut kanıtı yok");
  const neden = $("#pNeden");
  neden.replaceChildren();
  for (const x of r.oneriler) {
    const d = el("div", "pSatir");
    d.append(el("b", null, x.kod + " · " + x.profil + (x.kontrol ? " · Kontrol gerekli" : "")), el("div", null, x.neden.join(" ")));
    if (x.ayar.yuva_dondur !== undefined) d.append(el("div", "muted", x.ayar.yuva_dondur ? "Dönüşümlü yuva" : "Sabit yuva"));
    neden.appendChild(d);
  }
  for (const x of r.tahminler) {
    neden.appendChild(el("div", "pSatir", "Yerel model önerisi · " + x.kod + " → " + x.sinif + " · " + x.destek + "/" + x.komsu + " benzer sahne · " + x.kaynak.join(", ")));
  }
  if (!neden.childElementCount) neden.textContent = "Bu sahne için ek davranış önerisi yok.";
}

async function provaCalistir(olay, reji = PR.reji, yenile = false) {
  if (PR.mesgul || PR.canli) return;
  if (PR.bag) yerelKapat();
  PR.mesgul = true;
  $("#pHata").textContent = "";
  try {
    const model = MODEL;
    const r = await api("/api/prova", {olaylar: olay, surum: PR.sonuc?.surum, reji});
    if (model !== MODEL || r.sahne !== model.scene.name) throw new Error("Sahne değişti. Sayfayı yenileyin.");
    if (yenile && model === PR.model && PR.sonuc?.surum === r.surum) return;
    if (!olay.length) {
      PR.taslak.clear();
      PR.birlikte.clear();
      if (model !== PR.model) {
        PR.secim = null;
        $("#pRef").value = $("#pSon").value = "";
        farkTemizle();
      }
    }
    Object.assign(PR, {model, sonuc:r, olay, reji});
    provaCiz();
  } catch (e) {
    $("#pHata").textContent = e.message;
    if (yenile) {
      $("#pForm").hidden = true;
      $("#pGeri").disabled = $("#pKaydet").disabled = true;
      for (const id of ["pKartlar","pAktif","pLog","pNeden","pYol","pBaslik"]) $("#" + id).replaceChildren();
      PR.sonuc = null; PR.olay = [];
    }
  } finally { PR.mesgul = false; }
}

function provaAc() {
  if (PR.canli && PR.model === MODEL) return;
  if (PR.canli) yerelKapat();
  if (PR.model !== MODEL) $("#pKural").value = $("#pAra").value = "";
  return provaCalistir([], PR.model === MODEL ? PR.reji : null, true);
}

function pikselFarki(a, b, esik) {
  if (a.length !== b.length || a.length % 4 || !Number.isInteger(esik) || esik < 0 || esik > 255)
    throw new Error("Kanal toleransı 0 ile 255 arasında tam sayı olmalı.");
  let adet = 0;
  for (let i = 0; i < a.length; i += 4) {
    const fark = Math.max(Math.abs(a[i]-b[i]), Math.abs(a[i+1]-b[i+1]), Math.abs(a[i+2]-b[i+2]), Math.abs(a[i+3]-b[i+3])) > esik;
    if (fark) adet++;
    const gri = (a[i]+a[i+1]+a[i+2])/6;
    a[i] = fark ? 255 : gri; a[i+1] = a[i+2] = fark ? 32 : gri; a[i+3] = 255;
  }
  return adet;
}

let farkSira = 0;
function farkTemizle() {
  farkSira++;
  $("#pTuval").hidden = true;
  $("#pTuval").width = 0;
  $("#pFark").textContent = "";
}

async function karsilastir() {
  farkTemizle();
  const sira = farkSira, kareler = [];
  try {
    for (const id of ["pRef", "pSon"]) {
      const f = $("#" + id).files[0];
      if (!f || !["image/png","image/jpeg"].includes(f.type) || f.size > 32000000)
        throw new Error("İki PNG veya JPEG dosyası seçin. Dosya başına sınır 32 MB.");
      kareler.push(await createImageBitmap(f));
      if (sira !== farkSira) return;
    }
    const [a,b] = kareler, w = a.width, h = a.height;
    if (w !== b.width || h !== b.height) throw new Error("Kare boyutları farklı. Aynı çözünürlükte iki kare seçin.");
    if (w*h > 10000000) throw new Error("En fazla 10 milyon piksellik kareler destekleniyor.");
    const c = $("#pTuval"); c.width = w; c.height = h;
    const ctx = c.getContext("2d", {willReadFrequently:true});
    const [x,y] = kareler.map(img => {
      ctx.clearRect(0,0,w,h); ctx.drawImage(img,0,0);
      return ctx.getImageData(0,0,w,h);
    });
    const n = pikselFarki(x.data, y.data, $("#pEsik").valueAsNumber);
    ctx.putImageData(x,0,0); c.hidden = false;
    $("#pFark").textContent = n + " / " + w*h + " piksel farklı (%" + (100*n/(w*h)).toFixed(3) + ").";
  } catch (e) { if (sira === farkSira) $("#pFark").textContent = e.message; }
  finally { kareler.forEach(k => k.close()); }
}

function provaAyril() {
  if (PR.canli || PR.mesgul) {
    $("#pHata").textContent = "İşlem bitince Simülasyona dön düğmesini kullanın.";
    return false;
  }
  if (PR.bag) yerelKapat();
  return true;
}

function yerelGoster(mesaj) {
  const acik = !!PR.canli;
  $("#pYerel").dataset.acik = String(acik);
  $("#pKontrol").hidden = acik;
  $("#pEtkin").hidden = acik || !PR.bag;
  $("#pDurdur").hidden = !PR.bag;
  $("#pBagDurum").textContent = mesaj;
  $("#engineHint").textContent = acik ? "Yerel gönderim açık" : "Simülasyon";
  $("#pKip").textContent = acik ? "Yerel gönderim açık. VER, AL ve kısayollar açık test sahnesini değiştirir."
    : "Simülasyon açık. Komutlar yalnızca burada gösterilir.";
  $("#pAciklama").textContent = acik ? "Engine yanıtlayan komut sayısı üstte. Görüntüyü Artist’te kontrol edin. Otomatik AL için bu sekmeyi açık tutun."
    : "Son işlem üstte. Simülasyon saati yalnızca işlem yaptığınızda ilerler.";
}

function yerelKapat(mesaj = "Gönderim kapalı. Sahnedeki grafikler otomatik alınmadı.") {
  clearTimeout(PR.sayac);
  if (PR.bag) api("/api/yerel", {islem:"kapat", anahtar:PR.bag.anahtar}).catch(()=>{});
  PR.canli = false;
  PR.bag = null;
  yerelGoster(mesaj);
}

async function yerelKontrol() {
  if (PR.mesgul || PR.canli || !PR.sonuc) return;
  if (PR.reji) {
    $("#pHata").textContent = "Yerel deneme için önce Otomatik kurallara dön düğmesini kullanın.";
    return;
  }
  PR.mesgul = true;
  if (PR.bag) yerelKapat();
  $("#pHata").textContent = "";
  yerelGoster("Açık sahne kontrol ediliyor…");
  try {
    const bag = await api("/api/yerel", {islem:"kontrol", surum:PR.sonuc.surum, kart:PR.secim});
    PR.bag = bag;
    yerelGoster(bag.ad + " · " + (bag.yayinda ? "ON AIR AÇIK" : "ON AIR kapalı") +
      " · Yalnız test çıkışında etkinleştirin. Önceki prova adımları gönderilmez.");
  } catch(e) { yerelGoster(e.message); }
  finally { PR.mesgul = false; }
}

function yerelEtkin() {
  if (!PR.bag || PR.mesgul || PR.canli) return;
  if (PR.bag.dis !== (provaKart(PR.secim)?.sayfa?.sahne || "")) {
    yerelKapat("Hedef değişti. Engine’i yeniden kontrol edin.");
    return;
  }
  PR.canli = true;
  PR.olay = [];
  Object.assign(PR.sonuc, {aktif:[], adimlar:[], notlar:[], zaman:0});
  PR.sonuc.director_ms = {...PR.sonuc.director_ms, ...PR.bag.director_ms};
  yerelGoster(PR.bag.ad + " · " + (PR.bag.yayinda ? "ON AIR AÇIK · " : "") + "Yeni işlemler yerel Engine’e gönderilecek.");
  provaCiz();
}

function yerelSaat() {
  clearTimeout(PR.sayac);
  const hedef = Math.min(...PR.sonuc.aktif.filter(a => a.bitis != null).map(a => a.bitis));
  if (Number.isFinite(hedef)) {
    const ms = Math.max(20, hedef - PR.sonuc.zaman - (Date.now() - PR.sonAn) + 10);
    PR.sayac = setTimeout(() => { if (PR.canli) yerelAdim({islem:"bekle"}); }, ms);
  }
}

async function yerelAdim(olay) {
  if (PR.mesgul || !PR.canli) return;
  clearTimeout(PR.sayac);
  PR.mesgul = true;
  const bag = PR.bag;
  $("#pHata").textContent = "";
  yerelGoster(bag.ad + " · İşlem sürüyor…");
  try {
    const r = await api("/api/yerel", {islem:"adim", anahtar:bag.anahtar, sira:PR.olay.length, olay});
    if (PR.bag !== bag) return;
    PR.olay.push(r.yerel.olay);
    PR.sonuc = r;
    PR.sonAn = Date.now();
    provaCiz();
    yerelGoster(bag.ad + " · " + (bag.yayinda ? "ON AIR AÇIK · " : "") +
      (r.notlar?.at(-1) || (r.yerel.adet + " komut yanıtlandı.")));
  } catch(e) {
    if (e.status === 400 && olay.islem !== "bekle") {
      yerelGoster(bag.ad + " · İşlem gönderilmedi.");
      $("#pHata").textContent = e.message;
    } else {
      yerelKapat("Gönderim durdu. " + e.message);
      provaCiz();
    }
  } finally {
    PR.mesgul = false;
    if (PR.canli) yerelSaat();
  }
}

function provaIslem(o) {
  if (PR.canli) {
    const olay = {...o, fon:$("#pFon").value || undefined};
    delete olay.motor;
    return yerelAdim(olay);
  }
  const ms = Number($("#pMs").value ?? 2000);
  if (!Number.isInteger(ms) || ms < 0 || ms > 3600000) {
    $("#pHata").textContent = "Prova süresi 0–3600000 ms arasında olmalı."; return;
  }
  return provaCalistir([...PR.olay, {...o,ms,fon:$("#pFon").value || undefined}]);
}
if (typeof document !== "undefined") {
  $("#pKontrol").onclick = yerelKontrol;
  $("#pEtkin").onclick = yerelEtkin;
  $("#pDurdur").onclick = () => {
    if (PR.mesgul) return;
    yerelKapat();
    return provaCalistir([]);
  };
  document.addEventListener("keydown", e => {
    if ($("#prova").hidden || !PR.sonuc || e.ctrlKey || e.altKey || e.shiftKey || e.metaKey) return;
    const b = {F6: $("#pAlt"), F7: $("#pF7"), F8: $("#pTum")}[e.key];
    if (!b || b.hidden || b.disabled) return;
    e.preventDefault();
    if (!e.repeat) b.click();
  });
  $("#pForm").onsubmit = e => {
    e.preventDefault();
    const k = provaKart(PR.secim);
    const birlikte = {};
    if (k.id.startsWith("bant:")) {
      for (const o of PR.sonuc.kartlar.filter(x => x.kj_ile != null)) {
        if (PR.birlikte.get(o.id) ?? o.kj_ile) birlikte[o.id] = PR.taslak.get(o.id)?.[0] || "";
      }
    }
    const islem = e.submitter?.id === "pGuncelle" ? "guncelle" : e.submitter?.id === "pVerGuncelle" ? "ver_guncelle" : "ver";
    provaIslem({id:PR.secim, islem, deger:[...PR.taslak.get(PR.secim)],
      konum_ms: islem === "ver" && !$("#pKonumKutu").hidden ? Number($("#pKonum").value) : undefined,
      birlikte,
      motor:k.sayfa?.sahne ? $("#pMotor").value : undefined,
      mod:k.sayfa?.resim_grup ? $("#pMod").value : undefined, oto:!k.oto || $("#pSure").checked});
  };
  $("#pAl").onclick = () => provaIslem({id:PR.secim, islem:"al"});
  $("#pTum").onclick = () => provaIslem({islem:"tum"});
  $("#pF7").onclick = () => provaIslem({islem:"f7"});
  $("#pAlt").onclick = () => provaIslem({islem:"alt"});
  $("#pBekle").onclick = () => provaIslem({islem:"bekle"});
  $("#pGeri").onclick = () => provaCalistir(PR.olay.slice(0,-1));
  $("#pTemiz").onclick = () => provaCalistir([]);
  $("#pKaydet").onclick = () => {
    const icerik = PR.sonuc.sahne + (PR.canli ? " · Yerel Engine" : " · Simülasyon") + "\n\n" + PR.olay.map((_,i) => provaMetni(i)).join("\n\n");
    const a = el("a");
    a.href = URL.createObjectURL(new Blob([icerik], {type:"text/plain;charset=utf-8"}));
    a.download = "prova.txt"; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 1000);
  };
  $("#pKural").onchange = async e => {
    const f = e.target.files[0]; if (!f) return;
    try {
      const reji = JSON.parse(await f.text());
      if (!reji || typeof reji !== "object" || Array.isArray(reji)) throw new Error();
      await provaCalistir([], reji);
      if (PR.reji !== reji) e.target.value = "";
    } catch { e.target.value = ""; $("#pHata").textContent = "Kural dosyası JSON nesnesi olmalı."; }
  };
  $("#pOto").onclick = () => { $("#pKural").value = ""; provaCalistir([], null); };
  $("#pKiyas").onclick = karsilastir;
  for (const id of ["pRef","pSon","pEsik"]) $("#" + id).onchange = farkTemizle;
}
