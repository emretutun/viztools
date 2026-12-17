/* Reji uygulamasi sekmesi: sahne analizinden plan duzenleme, uretme ve guncelleme */
const UYG = { mod: "yeni", liste: null, meta: null, sorular: [], uygulamalar: [], hedefElle: false, sahneDamga: null, izle: null };

const GRUPLAR = [
  { k: "bant", baslik: "BANT", acik: "Tek seçimli satır. TEKLİ KJ VER / ÇİFTLİ KJ VER ile verilir." },
  { k: "kulakcik", baslik: "KULAKÇIK", acik: "Bandın üstüne eklenir. Metin yazılmaz, yalnızca giriş/çıkış oynar." },
  { k: "ozel", baslik: "ÖZEL BUTON", acik: "Kendi VER butonu olan tek satırlı tür (isimlik, lokasyon gibi)." },
  { k: "oge", baslik: "ÖĞE", acik: "Metinsiz grafik, ayrı VER / AL butonları (logo, kapak gibi)." },
];
const GRUP_ADI = { bant: "bant", kulakcik: "kulakçık", ozel: "özel buton", oge: "öğe" };

// ---------------------------------------------------------------- yukleme
async function uygYukle() {
  if (!MODEL) { $("#uPlan").innerHTML = '<div class="empty">Önce bir sahne yükleyin.</div>'; return; }
  if (UYG.sahneDamga === MODEL.scene.scanned_at && UYG.liste) { uygCiz(); return; }
  $("#uOnizleme").innerHTML = '<div class="yukleniyor">Sahne çözümleniyor, panel hazırlanıyor…</div>';
  try {
    const r = await api("/api/uygulama/analiz");
    UYG.sahneDamga = MODEL.scene.scanned_at;
    UYG.sorular = r.sorular; UYG.kararlar = r.kararlar || []; UYG.uygulamalar = r.uygulamalar; UYG.repos = r.repos; UYG.analizListe = r.liste;
    UYG.sahneAdi = r.sahne_adi;
    if (!$("#uAd").value.trim() && UYG.mod==="yeni") {
      $("#uAd").value=r.sahne_adi.replaceAll("_"," ")+" Reji";
      $("#uAd").oninput();
    }
    UYG.kelebekAday = r.kelebek_adaylari || [];
    UYG.kelebekElle = [];
    UYG.kelebekKaynak = UYG.kelebekAday.find(k=>r.sahne_yolu?.startsWith("/"+k.kaynak+"/"))?.kaynak || "";
    UYG.kelSecili = 0;
    UYG.viaDosyalari = r.via_files || [];
    UYG.kelebekSecili = null;   // null: henuz dokunulmadi (guncellemede plandakiler secili gelir)
    UYG.yolEngineden = !!r.yol_engineden;
    if (UYG.yolEngineden || !$("#uSahne").value) $("#uSahne").value = r.sahne_yolu || "";
    $("#uSahne").readOnly = UYG.yolEngineden;
    $("#uSahne").placeholder = "/KLASOR/ALT_KLASOR/KJ/" + r.sahne_adi;
    sahneYoluDuzelt();
    const sel = $("#uMevcut");
    sel.innerHTML = r.uygulamalar.length
      ? r.uygulamalar.map(u => `<option value="${esc(u.hedef)}">${esc(u.uygulama)}  ·  ${esc(u.sahne_adi)}</option>`).join("")
      : '<option value="">viztools ile üretilmiş uygulama bulunamadı</option>';
    const eslesen = r.uygulamalar.find(u => u.sahne_adi === r.sahne_adi || u.sahne_adi.split("_V")[0] === r.sahne_adi.split("_V")[0]);
    if (eslesen) sel.value = eslesen.hedef;
    await modDegistir(UYG.mod);
    if (UYG.mod === "yeni" && UYG.kararlar.some(k => !k.yanitlandi)) yanSec("not");   // arac tahmin yuruttu: once sor
    if (!UYG.yolEngineden && !$("#uSahne").value.trim()) ayrintiAc(true);   // sahne yolu engine'den okunamadi: elle yazilmali
  } catch (e) { toast(e.message, true); }
}

// ---------------------------------------------------------------- sorular: aracin tahmin yuruttugu noktalar
function kararCiz() {
  const kutu = $("#uKararlar"); kutu.innerHTML = "";
  const kararlar = UYG.mod === "yeni" ? (UYG.kararlar || []) : [];
  kutu.hidden = !kararlar.length;
  if (!kararlar.length) return;
  const acik = kararlar.filter(k => !k.yanitlandi).length;
  kutu.appendChild(el("div", "muted small", acik
    ? `Araç ${acik} noktada tahmin yürüttü. Tahmin doğruysa işaretli seçeneğe, değilse doğrusuna tıklayın. Yanıtınız bu sahneyle saklanır; sahneyi yeniden taradığınızda bir daha sorulmaz.`
    : "Bütün sorular yanıtlandı. Yanıtlar bu sahneyle saklanıyor; sahneyi yeniden taradığınızda da geçerli olur."));
  const diger = el("details");
  const oncelikli = k => !k.yanitlandi && (k.guven !== "yuksek" || k.id.startsWith("yuva:"));
  const ek = kararlar.filter(k => !oncelikli(k)).length;
  diger.appendChild(el("summary", null, "Güçlü tahminler ve yanıtlar (" + ek + ")"));
  kararlar.forEach(k => {
    const kart = el("div", "karar" + (k.yanitlandi ? " tamam" : ""));
    const bas = el("div", "karar-b");
    bas.appendChild(el("b", null, k.konu));
    bas.appendChild(el("span", "karar-r", k.yanitlandi ? "yanıtladınız" : "tahmin"));
    kart.appendChild(bas);
    kart.appendChild(el("div", "karar-s", k.soru));
    if (k.model) kart.appendChild(el("div", "muted small", "Benzer sahnelerin önerisi · " + k.model.sinif + " · " + k.model.kaynak.join(", ")));
    const sec = el("div", "karar-sec");
    k.secenekler.forEach(s => {
      const b = el("button", "karar-o" + (s.deger === k.secili ? " secili" : ""), s.etiket);
      b.type = "button";
      b.title = s.deger === k.secili && !k.yanitlandi ? "Aracın tahmini. Doğruysa tıklayıp onaylayın." : "";
      b.onclick = () => yanitVer(k.id, s.deger);
      sec.appendChild(b);
    });
    kart.appendChild(sec);
    if (k.yanitlandi) {
      const geri = el("button", "karar-geri", "Yanıtı sil, araç yeniden tahmin etsin");
      geri.type = "button"; geri.onclick = () => yanitVer(k.id, null);
      kart.appendChild(geri);
    }
    (oncelikli(k) ? kutu : diger).appendChild(kart);
  });
  if (ek) kutu.appendChild(diger);
}

async function yanitVer(id, deger) {
  try {
    const r = await api("/api/uygulama/yanit", { id, deger });
    UYG.kararlar = r.kararlar || []; UYG.sorular = r.sorular;
    const anahtar = (x) => x.grup + "|" + kodMetni(x);
    const kapali = new Set((UYG.analizListe ? UYG.analizListe.kalemler : []).filter(x => !x.secili).map(anahtar));
    r.liste.kalemler.forEach(x => { if (kapali.has(anahtar(x))) x.secili = false; });   // elle kapatilan kalemler kapali kalir
    const eskiCak = new Map((UYG.analizListe ? UYG.analizListe.kalemler : []).filter(x => x.veri.cakisir).map(x => [anahtar(x), x.veri.cakisir]));
    r.liste.kalemler.forEach(x => { if (eskiCak.has(anahtar(x))) x.veri.cakisir = eskiCak.get(anahtar(x)); });   // elle isaretlenen ust uste binenler de
    UYG.analizListe = r.liste;
    if (UYG.mod === "yeni") { gecmisIzle(); UYG.liste = r.liste; }
    uygCiz();
  } catch (e) { toast(e.message, true); }
}

async function modDegistir(mod) {
  UYG.mod = mod; gecmisSifirla();
  rejiHazirla();
  document.querySelectorAll(".rj-mod .seg-b").forEach(b => b.classList.toggle("active", b.dataset.mod === mod));
  document.querySelectorAll(".mod-yeni").forEach(x => (x.hidden = mod !== "yeni"));
  document.querySelectorAll(".mod-guncelle").forEach(x => (x.hidden = mod !== "guncelle"));
  $("#btnUret").textContent = mod === "yeni" ? "Üret ve derle" : "Güncelle ve derle";
  if (mod === "yeni") { UYG.liste = UYG.analizListe; UYG.meta = null; UYG.kelebekSecili = null; UYG.yerlesim = {}; UYG.yazilar = {}; uygCiz(); return; }
  await mevcutKontrol();
  if (!$("#yanNot").hidden) yanSec("ozellik");   // guncellemede soru sorulmaz: bos sekmede kalma
}

async function mevcutKontrol() {
  const hedef = $("#uMevcut").value;
  if (!hedef) { UYG.liste = null; UYG.meta = null; $("#uMevcutBilgi").textContent = ""; uygCiz(); return; }
  try {
    const r = await api("/api/uygulama/kontrol", { hedef });
    UYG.liste = r.liste; UYG.meta = r.plan; gecmisSifirla();
    rejiHazirla(r.plan.reji);
    UYG.yerlesim = Object.assign({}, r.plan.yerlesim || {});
    UYG.yazilar = Object.assign({}, r.plan.yazilar || {});   // uygulamanin kayitli elle yerlesimi
    if (!UYG.yolEngineden) $("#uSahne").value = r.plan.sahne || $("#uSahne").value;
    sahneYoluDuzelt();
    if (UYG.yolEngineden && r.plan.sahne && r.plan.sahne.toLowerCase() !== $("#uSahne").value.toLowerCase())
      $("#uSahneIpucu").textContent = `Uygulamadaki yol farklıydı (${r.plan.sahne}). Güncellemede engine'den okunan yol yazılacak.`;
    $("#uKelebek").value = r.plan.kelebek_klasoru || "";
    UYG.kelebekSecili = null;
    const yeni = r.liste.kalemler.filter(x => x.durum === "yeni").length, yok = r.liste.kalemler.filter(x => x.durum === "yok").length;
    $("#uMevcutBilgi").textContent = `${hedef}  ·  sahnede yeni: ${yeni}  ·  sahnede bulunamayan: ${yok}`;
    uygCiz();
  } catch (e) { toast(e.message, true); }
}

/** Yol sahnenin kendisini gostermeli: klasor yazildiysa sonuna sahne adini ekler. */
function sahneYoluDuzelt() {
  const kutu = $("#uSahne"), ad = UYG.sahneAdi || "";
  if (UYG.yolEngineden) { $("#uSahneIpucu").textContent = "Engine'den okundu. Elle yazmanız gerekmez."; return; }
  let v = kutu.value.trim().split(String.fromCharCode(92)).join("/").replace(/\/+$/, "");
  if (v && !v.startsWith("/")) v = "/" + v;
  let eklendi = false;
  if (v && ad && !ad.startsWith("#") && v.split("/").pop().toLowerCase() !== ad.toLowerCase()) { v += "/" + ad; eklendi = true; }
  kutu.value = v;
  $("#uSahneIpucu").textContent = !ad ? "" : eklendi ? `Sahne adı sona eklendi. Yol sahnenin kendisini göstermeli, klasörü değil.`
    : `Artist'te sol altta yazan yolun tamamı. Sonu sahne adıyla biter: …/${ad}`;
}

// ---------------------------------------------------------------- cizim
function kodMetni(x) {
  const v = x.veri;
  if (x.grup === "bant") return v.tek === v.cift ? v.tek : `${v.tek}  /  ${v.cift}`;
  if (x.grup === "ozel") return v.kod;
  return v.giris;
}
function izinliGruplar(x) {
  if (x.grup === "bant") return x.veri.anahtar === "" ? ["bant"] : (x.veri.tek === x.veri.cift ? ["bant", "ozel"] : ["bant"]);
  if (x.grup === "ozel") return ["ozel", "bant"];
  return ["kulakcik", "oge"];
}
function grupDegistir(x, yeni) {
  const v = x.veri;
  if (x.grup === "ozel" && yeni === "bant") x.veri = { anahtar: v.kod, etiket: v.etiket, tek: v.kod, cift: v.kod };
  else if (x.grup === "bant" && yeni === "ozel") x.veri = { kod: v.tek, etiket: v.etiket };
  x.grup = yeni;
}

/** x'i ana (NORMAL) bant yapar; onceki ana bant siradan bir banda doner. */
function anaBantYap(x) {
  const anahtarYap = (v) => (v.etiket || v.tek).toLocaleUpperCase("tr-TR").replace(/[ÇĞİÖŞÜ]/g, c => ({ "Ç": "C", "Ğ": "G", "İ": "I", "Ö": "O", "Ş": "S", "Ü": "U" }[c]))
    .replace(/[^A-Z0-9]+/g, "_").replace(/^_|_$/g, "") || v.tek;
  UYG.liste.kalemler.filter(k => k.grup === "bant" && k.veri.anahtar === "" && k !== x).forEach(k => {
    if (k.veri.etiket === "NORMAL") k.veri.etiket = k.veri.tek.replace(/_/g, " ");
    k.veri.anahtar = anahtarYap(k.veri);
  });
  x.veri.anahtar = ""; x.secili = true;
}

function uygulamaOzeti() {
  const proje=projeGecerli();
  const p=proje || UYG.meta;
  $("#uBaslik").textContent=proje?.ad || UYG.meta?.program_adi || UYG.sahneAdi || "Uygulama tasarımı";
  $("#uOzet").textContent=(1+(p?.programlar||[]).length)+" program · "+
    (p?.grafikler||[]).length+" grafik · "+planKelebekler().length+" kelebek"+(p?.programlar?.length?" (açılış)":"");
  $("#uProgramlar").hidden=!proje || PROJE.sonuc!==proje.secim || $("#projeSonuc").hidden;
  const yeni=UYG.mod==="yeni";
  const yol=yeni ? $("#uHedef").value : $("#uMevcut").value;
  $("#uKonum").textContent=yol ? "Çıktı klasörü  ·  "+yol : (yeni?"Klasör uygulama adına göre belirlenir.":"Güncellenecek uygulamayı seçin.");
  $("#uYolDegis").hidden=!yeni;
}
$("#uProgramlar").onclick=()=>{
  sayfaSec("sahne");
  $("#proje").hidden=false;
  $("#sayfaSahne").scrollTop=0;
};
$("#uYolDegis").onclick=()=>{ayrintiAc(true); $("#uHedef").focus();};

function uygCiz() {
  uygulamaOzeti();
  onizlemeIste();
  kelebekCiz();
  const so = $("#uSorular");
  if (UYG.sorular.length && UYG.mod === "yeni") {
    so.hidden = false;
    so.innerHTML = "<strong>Notlar</strong><ol>" + UYG.sorular.map(q => `<li>${esc(q)}</li>`).join("") + "</ol>";
  } else so.hidden = true;

  kararCiz();
  const acikSoru = UYG.mod === "yeni" ? (UYG.kararlar || []).filter(k => !k.yanitlandi).length : 0;
  const notVar = UYG.mod === "yeni" && (UYG.sorular.length || (UYG.kararlar || []).length);
  $("#dSoruOzet").textContent = acikSoru || "";
  $("#notBos").hidden = !!notVar;
  $("#dKalemOzet").textContent = UYG.liste ? UYG.liste.kalemler.filter(x => x.secili).length + "/" + UYG.liste.kalemler.length : "";
  const box = $("#uPlan"); box.innerHTML = "";
  if (!UYG.liste) { box.appendChild(el("div", "empty", UYG.mod === "yeni" ? "Önce bir sahne yükleyin." : "Güncellenecek uygulamayı seçin.")); return; }
  GRUPLAR.forEach(g => {
    const kal = UYG.liste.kalemler.filter(x => x.grup === g.k);
    const grp = el("div", "grp");
    const h = el("div", "grp-h"); h.appendChild(el("span", null, g.baslik)); h.appendChild(el("span", "muted small", g.acik)); grp.appendChild(h);
    if (!kal.length) grp.appendChild(el("div", "muted small", "  Bu sahnede yok."));
    kal.forEach(x => grp.appendChild(kalemSatiri(x)));
    box.appendChild(grp);
  });
}

function kalemSatiri(x) {
  const normal = x.grup === "bant" && x.veri.anahtar === "";
  if (normal) x.secili = x.durum !== "yok";
  const r = el("div", "kal" + (x.secili ? "" : " off"));
  const cb = el("input"); cb.type = "checkbox"; cb.checked = x.secili; cb.disabled = normal || x.durum === "yok";
  cb.onchange = () => { x.secili = cb.checked; r.classList.toggle("off", !x.secili); };
  r.appendChild(cb);
  const et = el("input", "input"); et.value = x.veri.etiket; et.oninput = () => (x.veri.etiket = et.value.toLocaleUpperCase("tr-TR"));
  et.onblur = () => (et.value = x.veri.etiket);
  r.appendChild(et);
  const kod = el("span", "kod", kodMetni(x)); kod.title = kodMetni(x); r.appendChild(kod);
  const tag = el("span", "tags");
  if (x.durum === "yeni") tag.appendChild(el("span", "tag yeni", "sahnede yeni"));
  if (x.durum === "yok") tag.appendChild(el("span", "tag yok", "sahnede yok"));
  if (x.grup === "bant" && x.durum !== "yok") {
    // ana bant: TEKLI / CIFTLI KJ VER'in hicbir sey secilmeden verdigi bant. Tam bir tane olmali.
    const lb = el("label", "ana" + (normal ? " secili" : "")), rd = el("input");
    rd.type = "radio"; rd.name = "anaBant"; rd.checked = normal;
    rd.onchange = () => { anaBantYap(x); uygCiz(); };
    lb.appendChild(rd); lb.appendChild(document.createTextNode(" ana bant")); tag.appendChild(lb);
  }
  r.appendChild(tag);
  const izin = izinliGruplar(x);
  if (izin.length > 1) {
    const s = el("select", "select");
    izin.forEach(g => { const o = el("option", null, GRUP_ADI[g]); o.value = g; s.appendChild(o); });
    s.value = x.grup; s.onchange = () => { grupDegistir(x, s.value); uygCiz(); };
    r.appendChild(s);
  } else r.appendChild(el("span", "muted small", GRUP_ADI[x.grup]));
  return r;
}

// ---------------------------------------------------------------- kelebekler
// Kelebek ayri sahnedir: Artist'te acilip taranir; taranmis kelebekler burada listelenir, secilenler uygulamaya eklenir.
/** Kelebek kimligi: sahne yolu. Ayni adli sahne (3LU_SAG_DSF) her programda ayri sahnedir; taranmamis olan "elle/<ad>". */
const kid = k => (k.sahne || ("elle/" + k.anahtar)).toLowerCase();

function kelebekSecim() {
  if (UYG.kelebekSecili) return UYG.kelebekSecili;
  const plandaki = (projeGecerli()?.kelebekler || UYG.meta?.kelebekler || []).map(kid);
  return UYG.kelebekSecili = new Set(plandaki);
}

function kelebekTumu() {
  const tumu = new Map();
  for (const k of [...(UYG.kelebekElle || []), ...(UYG.meta?.kelebekler || []), ...(UYG.kelebekAday || [])])
    tumu.set(kid(k), k);
  for (const k of projeGecerli()?.kelebekler || [])
    tumu.set(kid(k), {...tumu.get(kid(k)), ...k});
  return [...tumu.values()];
}

// Adla eklemede gerçek taramayı kullan. Aynı adlı iki projeden rastgele birini seçme.
function kelebekBul(ad, klasor, tumu) {
  const yol = ad.includes("/") ? "/" + ad.replace(/^\/+/, "") : "";
  const isim = yol ? yol.split("/").pop() : ad;
  const taramalar = tumu.filter(k => araMetin(k.anahtar) === araMetin(isim));
  let aday = taramalar.filter(k => k.sahne);
  if (yol) aday = aday.filter(k => kid(k) === yol.toLowerCase());
  else if (klasor) aday = aday.filter(k => kid(k).slice(0, kid(k).lastIndexOf("/")) === kelebekKlasoru(klasor).toLowerCase());
  else if (UYG.kelebekKaynak)
    aday = aday.filter(k => k.kaynak === UYG.kelebekKaynak);
  if (aday.length === 1) return {k:aday[0]};
  if (aday.length > 1) return {hata:ad+" birden fazla projede var. Kaynak seçin veya tam sahne yolunu yazın."};
  if (!yol && klasor && !taramalar.some(k=>k.sahne) && taramalar.length === 1)
    return {k:taramalar[0]};
  if (!yol && !taramalar.length) {
    const k = kelebekAddan(ad);
    if (k) return {k};
  }
  return {hata:ad+" için geçerli sahne yolu bulunamadı. Kelebek klasörünü kontrol edin veya .via arşivini okuyun."};
}

function kelebekIsaretle(k, durum) {
  const secili = kelebekSecim();
  if (!durum) { secili.delete(kid(k)); return; }
  for (const diger of kelebekTumu())
    if (araMetin(diger.anahtar) === araMetin(k.anahtar)) secili.delete(kid(diger));
  secili.add(kid(k));
}

function kelebekYenile(son) {
  if (son) {
    UYG.grSekme = "Kelebek";
    UYG.kelSecili = Math.max(0, planKelebekler().findIndex(k => k.anahtar === son.anahtar));
  }
  kelebekCiz();
  uygulamaOzeti();
  onizlemeIste();
}

/** Taranmamis kelebek: Show TV adlandirmasiyla (ISIM1 / TITLE1 / isimlik_bg_1) addan kurulur; pencere sayisi addaki 2LI / 3LU'dan. */
function kelebekAddan(ad) {
  const m = /(^|_)(\d)_?(LI|LU)(_|$)/i.exec(ad); if (!m) return null;
  const n = +m[2], pencereler = [];
  for (let i = 1; i <= n; i++) pencereler.push({ isim: "$ISIM" + i, titr: "$TITLE" + i, gizle: "$isimlik_bg_" + i, titr_gizle: true });
  return { anahtar: ad, etiket: ad.replace(/_/g, " "), sahne: "", akis: "duz", pencereler, adet: n, kaynak: "elle (taranmadı)" };
}

function kelebekKlasoru(yol) {
  const ad = yol.trim().replace(/^\/+|\/+$/g, "");
  return ad ? "/" + ad : "";
}

function kelebekCiz() {
  const kutu = $("#uKelebekler"); if (!kutu) return;
  kutu.innerHTML = "";
  $("#dKelebekOzet").textContent = kelebekSecim().size || "";
  const secili = kelebekSecim(), tumu = kelebekTumu(), klasor = kelebekKlasoru($("#uKelebek").value);
  const pr = projeGecerli();
  if (pr) {
    const d = el("div", "proje-ozet");
      d.appendChild(el("b", null, "Açılış programı · " + pr.ad));
      pr.programlar.forEach(p=>d.appendChild(el("div","small",p.ad+" · "+p.sahne.split("/").pop()+" · "+p.grafikler.length+" grafik, "+p.kelebekler.length+" kelebek")));
    d.appendChild(el("div", "small", "KELEBEK sekmesi · " + secili.size + " sahne"));
    [...new Set(pr.grafikler.map(g => g.klasor))].forEach(k =>
      d.appendChild(el("div", "small", k + " sekmesi: " + pr.grafikler.filter(g => g.klasor === k).map(g => g.etiket).join(", "))));
    d.appendChild(el("div", "muted small", "GRAFİK penceresindeki sekmeleri değiştirmek için Programları düzenle düğmesini kullanın."));
    kutu.appendChild(d);
    $("#dKelebekOzet").textContent = planKelebekler().length || "";
  }
  kutu.appendChild(el("div", "muted small",
    "Kayıtlı sahneyi adıyla veya tam yoluyla ekleyin. Birden çok ad için araya virgül koyun. Taranmamış 2LI / 3LU sahnelerde klasör ve standart isim alanları kullanılır."));

  if ((UYG.viaDosyalari || []).length) {
    const s = el("div"), sec = document.createElement("select"), b = el("button", "btn", "Arşivdeki kelebekleri topluca al");
    s.style.cssText = "display:flex;gap:6px;margin:6px 0"; sec.className = "input"; sec.style.flex = "1"; b.type = "button";
    UYG.viaDosyalari.forEach(v => { const o = el("option", null, v.name); o.value = v.path; sec.appendChild(o); });
    b.onclick = async () => {
      b.disabled = true; b.textContent = "Arşiv okunuyor...";
      try {
        const r = await api("/api/kelebek/via", { path: sec.value, klasor });
        UYG.kelebekAday = r.kelebek_adaylari || []; UYG.kelebekKaynak = sec.options[sec.selectedIndex].text;
        toast(r.alinan.length + " kelebek sahnesi alındı" + (r.hatali.length ? ", " + r.hatali.length + " sahne okunamadı" : ""));
      } catch (e) { toast(e.message, true); }
      kelebekCiz();
    };
    s.appendChild(sec); s.appendChild(b); kutu.appendChild(s);
  }

  // (3) addan ekleme
  const e = el("div"), giris = document.createElement("input"), eb = el("button", "btn", "Adıyla ekle");
  e.style.cssText = "display:flex;gap:6px;margin:6px 0"; giris.className = "input mono"; giris.style.flex = "1"; eb.type = "button";
  giris.placeholder = "Sahne adı veya tam yolu";
  giris.onkeydown = event => { if (event.key === "Enter") { event.preventDefault(); eb.click(); } };
  eb.onclick = () => {
    const adlar = giris.value.split(/[,;]+/).map(x=>x.trim()).filter(Boolean)
      .flatMap(x=>x.includes("/") || tumu.some(k=>araMetin(k.anahtar)===araMetin(x)) ? [x] : x.split(/\s+/));
    const kotu = [];
    let son;
    UYG.kelebekElle = UYG.kelebekElle || [];
    for (const ad of adlar) {
      const {k,hata} = kelebekBul(ad, klasor, kelebekTumu());
      if (hata) { kotu.push(hata); continue; }
      if (!kelebekTumu().some(x => kid(x) === kid(k))) UYG.kelebekElle.push(k);
      kelebekIsaretle(k,true);
      son = k;
    }
    if (son) { kelebekYenile(son); gorunumSec("kelebek"); }
    if (kotu.length) toast(kotu.join(" "),true);
    else if (son) toast(son.anahtar+" seçili · "+secili.size+" kelebek");
  };
  e.appendChild(giris); e.appendChild(eb); kutu.appendChild(e);
  if (!tumu.length) return;

  // kaynak suzgeci: baska programin taramalari listeyi doldurmasin
  const kaynaklar = [...new Set(tumu.map(k => k.kaynak || "tarama"))];
  if (UYG.kelebekKaynak && !kaynaklar.includes(UYG.kelebekKaynak)) UYG.kelebekKaynak = "";
  const goster = tumu.filter(k => !UYG.kelebekKaynak || (k.kaynak || "tarama") === UYG.kelebekKaynak || secili.has(kid(k)));
  const ust = el("div"), suz = document.createElement("select"), hepsi = el("button", "btn", "Görünenleri seç"), hic = el("button", "btn", "Seçimi kaldır");
  ust.style.cssText = "display:flex;gap:6px;margin:6px 0"; suz.className = "input"; suz.style.flex = "1"; hepsi.type = hic.type = "button";
  [["", "Kaynak: hepsi (" + tumu.length + ")"], ...kaynaklar.map(k => [k, k + " (" + tumu.filter(x => (x.kaynak || "tarama") === k).length + ")"])]
    .forEach(([v, t]) => { const o = el("option", null, t); o.value = v; suz.appendChild(o); });
  suz.value = UYG.kelebekKaynak || "";
  suz.onchange = () => { UYG.kelebekKaynak = suz.value; kelebekCiz(); };
  hepsi.onclick = () => {
    const liste = goster.filter(k => (!UYG.kelebekKaynak || k.kaynak === UYG.kelebekKaynak) && (k.sahne || klasor));
    if (new Set(liste.map(k=>araMetin(k.anahtar))).size !== liste.length)
      return toast("Aynı adda sahneler var. Önce kaynak seçin.", true);
    liste.forEach(k => kelebekIsaretle(k,true));
    kelebekYenile();
  };
  hic.onclick = () => { secili.clear(); kelebekYenile(); };
  ust.appendChild(suz); ust.appendChild(hepsi); ust.appendChild(hic); kutu.appendChild(ust);
  kutu.appendChild(el("div", "muted small", secili.size + " kelebek seçili"));

  goster.forEach(k => {
    const satir = el("label"), c = document.createElement("input"), yazi = el("span", "small");
    satir.style.cssText = "display:flex;gap:8px;align-items:flex-start;margin:4px 0;cursor:pointer";
    c.type = "checkbox"; c.checked = secili.has(kid(k)); c.style.marginTop = "3px";
    c.onchange = () => { kelebekIsaretle(k,c.checked); kelebekYenile(c.checked ? k : null); };
    const akis = { duz: "yazı + katman", stage: "tüm animasyon", director: "IN / İSİM animasyonlu" }[k.akis] || k.akis;
    const yol = k.sahne || (klasor ? klasor + "/" + k.anahtar : "YOL YOK: kelebek klasörünü yazın");
    yazi.textContent = `${k.etiket} · ${k.adet || (k.pencereler || []).length} pencere · ${akis} · ${yol} · ${k.kaynak || "tarama"}`;
    satir.appendChild(c); satir.appendChild(yazi); kutu.appendChild(satir);
  });
}

/** Program klasorunden gelen sahneler (app.js: projeUygula): kelebekler ve grafik sekmeleri plana eklenir. */
function projeGecerli() {
  const p=UYG.proje, s=MODEL?.scene;
  return p && s && p.kj===s.name && p.damga===s.scanned_at && (!s.path || p.sahne===s.path) ? p : null;
}
function projeEkleri(plan) {
  const p = projeGecerli(); if (!p) return;
  // Seçim ilk açılışta programdan gelir. Kullanıcının kaldırdıklarını geri ekleme.
  plan.kelebekler ??= p.kelebekler;
  plan.grafikler = p.grafikler;
  plan.program_adi = p.ad;
  plan.programlar = p.programlar;
}

function kelebekPlan(klasor) {
  const secili = kelebekSecim();
  klasor = kelebekKlasoru(klasor);
  return kelebekTumu().filter(k => secili.has(kid(k))).map(k => {
    const c = Object.assign({}, k); delete c.kaynak;
    // Klasörü yalnızca yolu eksik sahnelerde kullan.
    if (!c.sahne && klasor) c.sahne = klasor + "/" + c.anahtar;
    return c;
  });
}

// ---------------------------------------------------------------- onizleme + tasarimci
// Sekmenin ana ekrani: uygulama uretilmeden panelin gorunumu ve duzenlenmesi. Sunucu, uretecin Designer'a yazacagi
// kontrollerin ayni hesabini doner (/api/uygulama/onizleme); burada olcekli cizilir ve duzenlenir.
//   tasima / boyut  -> UYG.yerlesim {kontrol adi: {x, y, w, h}}      (plan.yerlesim)
//   yazi            -> kalemin etiketi ya da UYG.yazilar {ad: yazi}  (plan.yazilar)
//   kaldirma        -> kalemin secimi kalkar (Panel kalemleri'nden geri eklenir)
const OZ_RENK = { LimeGreen: "#32cd32", Khaki: "#f0e68c", Red: "#e02020", LightGray: "#d3d3d3", MediumAquamarine: "#66cdaa" };
const TAS_IZGARA = 4, TAS_YAPIS = 6, TAS_UST = 18, TAS_ALT = 704;
let ozT = null, ozSon = null;
Object.assign(UYG, { tasarim: true, gorunum: "kj", gecmis: [], ileri: [], sonDurum: null, secim: new Set(), kelSecili: 0 });
function onizlemeIste() { clearTimeout(ozT); ozT = setTimeout(onizlemeCiz, 250); }

// ---- geri al / yinele: her degisiklikten onceki durum saklanir (kalemler, yerlesim, yazilar, kelebek secimi)
function durumAl() {
  return JSON.stringify({ liste: UYG.liste, yerlesim: UYG.yerlesim || {}, yazilar: UYG.yazilar || {},
    kelebek: UYG.kelebekSecili ? [...UYG.kelebekSecili] : null, elle: UYG.kelebekElle || [] });
}
function durumUygula(s) {
  const d = JSON.parse(s);
  UYG.liste = d.liste; if (UYG.mod === "yeni") UYG.analizListe = d.liste;
  UYG.yerlesim = d.yerlesim; UYG.yazilar = d.yazilar; UYG.kelebekElle = d.elle;
  UYG.kelebekSecili = d.kelebek ? new Set(d.kelebek) : null;
  UYG.secim = new Set(); UYG.sonDurum = s;
  uygCiz();
}
function gecmisIzle() {
  if (!UYG.liste) { UYG.sonDurum = null; return; }
  const s = durumAl();
  if (UYG.sonDurum !== null && s !== UYG.sonDurum) {
    UYG.gecmis.push(UYG.sonDurum); if (UYG.gecmis.length > 100) UYG.gecmis.shift();
    UYG.ileri = [];
  }
  UYG.sonDurum = s;
}
function gecmisSifirla() { UYG.gecmis = []; UYG.ileri = []; UYG.sonDurum = null; aracGuncelle(); }
function geriAl() { gecmisIzle(); if (!UYG.gecmis.length) return; UYG.ileri.push(UYG.sonDurum); durumUygula(UYG.gecmis.pop()); }
function yinele() { gecmisIzle(); if (!UYG.ileri.length) return; UYG.gecmis.push(UYG.sonDurum); durumUygula(UYG.ileri.pop()); }

function aracGuncelle() {
  if (!$("#tGeri")) return;
  $("#tGeri").disabled = !UYG.gecmis.length; $("#tIleri").disabled = !UYG.ileri.length;
  const kj = UYG.gorunum === "kj", n = UYG.secim ? UYG.secim.size : 0;
  $("#tOto").disabled = !kj;
  $("#gorKj").classList.toggle("active", kj); $("#gorKelebek").classList.toggle("active", !kj);
  $("#tasIpucu").hidden = !kj;
  $("#tTam").textContent = UYG.buyuk ? "Küçült (Esc)" : "Tam ekran";
}

async function onizlemeCiz() {
  const kutu = $("#uOnizleme"); if (!kutu) return;
  gecmisIzle(); aracGuncelle();
  if (!UYG.liste) { kutu.style.height = ""; kutu.innerHTML = '<div class="muted small" style="padding:10px">Sahne yüklenince burada görünür.</div>'; return; }
  let plan;
  try { plan = planKur(); } catch (e) { kutu.style.height = ""; kutu.innerHTML = `<div class="oz-uyari" style="padding:10px">${esc(e.message)}</div>`; return; }
  plan.kelebekler = kelebekPlan($("#uKelebek").value.trim());
  projeEkleri(plan);
  plan.yerlesim = UYG.yerlesim || {};
  plan.yazilar = UYG.yazilar || {};
  plan.uygulama = UYG.mod === "guncelle" && UYG.meta ? UYG.meta.uygulama : $("#uAd").value.trim();
  try { ozSon = await api("/api/uygulama/onizleme", { plan }); }
  catch (e) { kutu.style.height = ""; kutu.innerHTML = `<div class="oz-uyari" style="padding:10px">${esc(e.message)}</div>`; return; }
  onizlemeBoya();
}

function olcekHesapla(kutu, W, H) {
  if (UYG.buyuk) return Math.min((window.innerWidth - 60) / W, (window.innerHeight - 90) / H);
  const ust = kutu.parentElement, cs = getComputedStyle(ust);   // ic bosluk dusulur, yoksa yatay kaydirma cikar
  const en = (ust.clientWidth || 800) - parseFloat(cs.paddingLeft || 0) - parseFloat(cs.paddingRight || 0) - 4;
  return Math.min(1.15, en / W);
}

function onizlemeBoya() {
  const kutu = $("#uOnizleme"); if (!kutu) return;
  kutu.classList.toggle("oz-buyuk", !!UYG.buyuk); $("#tasArac").classList.toggle("buyuk", !!UYG.buyuk);
  aracGuncelle();
  if (UYG.gorunum === "kelebek") grafikPencereBoya(kutu); else if (ozSon) kjBoya(kutu, ozSon);
  ozellikCiz();
}

// ---- GRAFIK penceresi (GrafikForm'un yerlesimi; duzenlenmez, yalnizca gosterilir): Kelebek sekmesi + klasor sekmeleri
function planKelebekler() { const p = { kelebekler: kelebekPlan($("#uKelebek").value.trim()) }; projeEkleri(p); return p.kelebekler; }
function planGrafikler() { const p = projeGecerli(); return p ? p.grafikler : (UYG.mod === "guncelle" && UYG.meta && UYG.meta.grafikler) || []; }
const resimAdresi = (yol) => "/api/proje/resim?yol=" + encodeURIComponent(yol);

function grafikPencereBoya(kutu) {
  const grafikler = planGrafikler(), kelebekler = planKelebekler(), sekmeler = [];
  if (kelebekler.length) sekmeler.push("Kelebek");
  [...new Set(grafikler.map(g => g.klasor))].forEach(k => sekmeler.push(k));
  const kisayollar = [...new Set(kelebekler.map(k=>k.bolum).filter(b=>b && !sekmeler.includes(b)))];
  sekmeler.push(...kisayollar);
  if (!sekmeler.length) { kelebekBoya(kutu); return; }
  if (!sekmeler.includes(UYG.grSekme)) UYG.grSekme = grafikler[0]?.klasor || sekmeler[0];
  if (UYG.grSekme === "Kelebek") kelebekBoya(kutu, kelebekler);
  else if (kisayollar.includes(UYG.grSekme)) kelebekBoya(kutu, kelebekler.filter(k=>k.bolum===UYG.grSekme));
  else grafikSayfaBoya(kutu, grafikler.filter(g => g.klasor === UYG.grSekme));
  const serit = el("div", "oz-sekme");
  sekmeler.forEach(a => { const b = el("button", a === UYG.grSekme ? "sec" : null, a); b.type = "button"; b.onclick = () => { UYG.grSekme = a; UYG.kelSecili = 0; onizlemeBoya(); }; serit.appendChild(b); });
  kutu.prepend(serit);
  const p = kutu.querySelector(".oz-pencere"); if (p) p.style.top = "34px";
  if (kutu.style.height) kutu.style.height = (parseFloat(kutu.style.height) + 34) + "px";
}

function grafikSayfaBoya(kutu, sahneler) {
  const W=1486, H=700, olcek=olcekHesapla(kutu,W,H);
  kutu.replaceChildren();
  kutu.style.height=Math.ceil(H*olcek)+"px";
  kutu.style.width=Math.ceil(W*olcek)+"px";
  const p=el("div","oz-pencere oz-grafik");
  p.style.cssText="width:"+W+"px;height:"+H+"px;transform:scale("+olcek+")";
  kutu.appendChild(p);
  const tum=[...sahneler].sort((a,b)=>b.gruplar.length-a.gruplar.length)
    .flatMap(s=>s.gruplar.map(g=>({s,g})));
  if(!tum.length) return;
  const bolumler=[...new Set(tum.map(t=>t.g.bolum||""))];
  UYG.grSecim ||= {};
  const sec=UYG.grSecim[UYG.grSekme] ||= {};
  if(!bolumler.includes(sec.bolum)) sec.bolum=bolumler[0];
  const liste=tum.filter(t=>(t.g.bolum||"")===sec.bolum);
  const {s,g}=liste[sec.g] || liste[0];
  const bar=el("div","gr-bar");
  if(bolumler.length>1) for(const ad of bolumler) {
    const b=el("button",ad===sec.bolum?"sec":"",ad||"Diğer"); b.type="button";
    b.onclick=()=>{sec.g=0;sec.bolum=ad;onizlemeBoya();}; bar.appendChild(b);
  }
  const sol=el("div","gr-pane"), govde=el("div","gr-pane"), sag=el("div","gr-pane");
  p.append(bar,sol,govde,sag);
  sol.appendChild(el("h3",null,"GRAFİKLER   /   "+liste.length));
  liste.forEach((t,i)=>{
    const b=el("button",t.g===g?"sec":"",t.g.ad==="SAHNE"?t.s.etiket:t.g.etiket);
    b.type="button";
    if(sahneler.length>1 && t.g.ad!=="SAHNE") b.appendChild(el("small",null,t.s.etiket));
    b.onclick=()=>{sec.g=i;onizlemeBoya();}; sol.appendChild(b);
  });
  govde.appendChild(el("h3",null,g.etiket+"   /   "+g.alanlar.length+" alan"));
  const form=el("div","gr-form"), matris=new Map(), kolonlar=new Set();
  govde.appendChild(form);
  for(const a of g.alanlar){
    const es=a.ad.match(/^(.*?)(?:SIRA|SATIR) (\d+)(?: (.*))?$/);
    if(es) {
      const yon=es[1].trim().match(/(?:^| )(EV|DEP|SOL|SAG)$/)?.[1]||"";
      const kol=(yon+" "+(es[3]||"DEĞER")).trim().replace(/ ALTERNATIF$/,"");
      const no=es[2]+(a.ad.endsWith(" ALTERNATIF")?"*":"");
      if(!matris.has(no)) matris.set(no,new Map());
      if(!matris.get(no).has(kol)) {
        matris.get(no).set(kol,a.ornek||""); kolonlar.add(kol); continue;
      }
    }
    const f=el("div",a.ad==="YAZI"||a.ornek?.length>70?"uzun":"",a.ad);
    f.appendChild(el("span",null,a.ornek||"")); form.appendChild(f);
  }
  if(matris.size) {
    const table=el("table","oz-tablo");
    const row=(tag,v)=>{const r=el("tr"); for(const c of v)r.appendChild(el(tag,null,c));table.appendChild(r);};
    row("th",["#",...kolonlar]);
    for(const [no,m] of matris)row("td",[no,...[...kolonlar].map(k=>m.get(k)||"")]);
    govde.appendChild(table);
  }
  govde.appendChild(el("p","muted",s.sahne));
  sag.append(el("h3",null,"KUMANDA"),el("p",null,"Tasarım önizlemesi"),
    el("div","gr-ver",g.sayfalar?.length?"VER  1. SAYFA":"VER"),el("div","gr-btn","AL"),el("div","gr-btn","VERİ GÜNCELLE"));
  (g.sayfalar||[]).forEach((_,i)=>sag.appendChild(el("div","gr-btn","VER  "+(i+2)+". SAYFA")));
  (g.resimler||[]).forEach(a=>sag.appendChild(el("div","gr-btn",a.ad)));
  if(s.resim){const img=el("img");img.src=resimAdresi(s.resim);img.alt=s.etiket;img.style.width="100%";sag.appendChild(img);}
}
function kjBoya(kutu, r) {
  const UST = 46, W = r.pencere.w, H = r.pencere.h + UST, olcek = olcekHesapla(kutu, W, H);
  kutu.innerHTML = ""; kutu.style.height = Math.ceil(H * olcek) + "px"; kutu.style.width = Math.ceil(W * olcek) + "px";
  const p = el("div", "oz-pencere"); p.style.width = W + "px"; p.style.height = H + "px"; p.style.transform = `scale(${olcek})`;
  const kutuKoy = (cls, b, ust) => { const d = el("div", cls); d.style.left = b.x + "px"; d.style.top = (b.y + (ust ? UST : 0)) + "px"; d.style.width = b.w + "px"; d.style.height = b.h + "px"; return d; };

  p.classList.add("oz-reji");
  const ust = el("div", "oz-ust");
  ust.appendChild(el("span", null, "KJ REJİ  ·  BAĞLAN"));
  ust.appendChild(el("span", null, "GRAFİK-1  ·  BAĞLAN"));
  const kel = el("span", null, r.grafik ? `GRAFİK (${(r.kelebek ? 1 : 0) + new Set((projeGecerli() || { grafikler: [] }).grafikler.map(g => g.klasor)).size} sekme)` : r.kelebek ? `KELEBEK (${r.kelebek})` : "KELEBEK"); if (!r.kelebek && !r.grafik) kel.style.color = "#999";
  kel.style.cursor = "pointer"; kel.title = "Kelebek penceresinin önizlemesi"; kel.onclick = () => gorunumSec("kelebek"); ust.appendChild(kel);
  const ad = el("span", null, r.uygulama || "(uygulama adı)"); ad.style.marginLeft = "auto"; ad.style.background = "transparent"; ad.style.border = "0"; ust.appendChild(ad);
  p.appendChild(ust);

  const bol = kutuKoy("oz-bolge", r.bolumler, true);
  bol.append(el("div","oz-b","BÖLÜMLER"),el("div","oz-sat","ARA"),el("div","oz-aktif","1　 Örnek (sahneden)"));
  p.appendChild(bol);
  const lst = kutuKoy("oz-bolge", r.liste, true); lst.appendChild(el("div", "oz-b", "KJ LİSTESİ"));
  const t = el("table", "oz-tablo"), hr = el("tr");
  r.sutunlar.forEach(s => hr.appendChild(el("th", null, s))); t.appendChild(hr);
  r.satirlar.forEach(row => { const tr = el("tr"); row.forEach(c => tr.appendChild(el("td", null, c))); t.appendChild(tr); });
  lst.appendChild(t); p.appendChild(lst);
  const deg = kutuKoy("oz-bolge", r.degerler, true);
  const hizli = kutuKoy("oz-bolge", {...r.degerler,x:r.bolumler.x,w:r.bolumler.w}, true);
  const alan = (ad, metin) => {
    const d = el("div","oz-sat",ad); d.appendChild(el("span",null,metin || "")); return d;
  };
  deg.append(el("div","oz-b","SEÇİLİ KJ     /     01"),el("div","oz-sat","↑　↓　　SİL　　KAYDET"),
    alan(r.cift ? "Üst satır" : "KJ metni", r.ornek?.satir1));
  hizli.append(el("div","oz-b","HIZLI GİRİŞ"),el("div","oz-sat","□　ACİL DURUM KJ"),alan(r.cift ? "Üst satır" : "KJ metni"));
  if (r.cift) { deg.appendChild(alan("Alt satır",r.ornek?.satir2)); hizli.appendChild(alan("Alt satır")); }
  deg.appendChild(alan("Yeni tür", "YENİ KJ EKLE"));
  p.append(deg,hizli);

  const kum = kutuKoy("oz-kumanda", r.kumanda, true);
  kum.appendChild(el("div","oz-b","YAYIN KUMANDASI"));
  r.kontroller.forEach(c => {
    const sinif = c.tur === "Button" ? "oz-btn" : c.tur === "CheckBox" ? (c.ad.startsWith("cbx_bant_") || c.ad.startsWith("cbx_kul_") ? "oz-sec" : "oz-lbl") : c.tur === "Label" ? "oz-lbl" : "oz-kutu";
    const d = el("div", "oz-k oz-tas " + sinif);
    d.style.left = c.x + "px"; d.style.top = c.y + "px"; d.style.width = c.w + "px"; d.style.height = c.h + "px"; d.title = c.ad;
    if (c.tur === "Button" && c.renk==="LimeGreen") d.classList.add("oz-yesil");
    if (c.pasif) d.classList.add("pasif");
    d.dataset.ad = c.ad;
    if (c.elle) d.classList.add("oz-elle");
    if (UYG.secim.has(c.ad)) d.classList.add("oz-secim");
    d.onpointerdown = ev => tasBasla(ev, c, olcek, r);
    d.ondblclick = ev => { ev.stopPropagation(); tasAdlandir(c); };
    if (sinif === "oz-sec" && c.secili) d.classList.add("secili");
    if (c.tur === "DataGridView") {
      d.style.display = "block"; d.style.padding = "0";
      const it = el("table", "oz-tablo"), ih = el("tr"); ["İSİM", "TİTR / ÜNVAN"].forEach(s => ih.appendChild(el("th", null, s))); it.appendChild(ih);
      (r.isimler.length ? r.isimler : [["", ""]]).forEach(row => { const tr = el("tr"); row.forEach(x => { const td = el("td", null, x); td.style.background = "#f0fff0"; tr.appendChild(td); }); it.appendChild(tr); });
      d.appendChild(it);
    } else if (c.tur === "ComboBox") { d.textContent = (c.metin || (c.ad === "cmb_Fon" ? "FON seçimi" : c.ad.startsWith("cmb_ogegrup_") ? "listeden seçilir" : "")) + "  ▾"; }
    else if (c.tur === "CheckBox" && sinif === "oz-lbl") { d.textContent = (c.secili ? "☑ " : "☐ ") + c.metin; d.style.fontWeight = "400"; d.style.fontSize = "11px"; }
    else d.textContent = c.metin;
    if (!r.cift && c.ad==="btn_tek_ver" && c.metin==="TEKLİ KJ VER") d.textContent="KJ VER";
    if (!r.cift && c.ad==="btn_cift_ver" && c.metin==="ÇİFTLİ KJ VER") {
      d.textContent="SADECE VERİ"; d.classList.remove("oz-yesil");
    }
    if (c.tur === "Label" && c.ad === "lbl_YayinTuru") d.style.color = "#8b0000";
    if (UYG.secim.has(c.ad)) d.appendChild(el("div", "oz-tutamac"));
    kum.appendChild(d);
  });
  kum.onpointerdown = () => { if (UYG.secim.size) { UYG.secim = new Set(); tasSecimGoster(); } };
  p.appendChild(kum);
  const tum = kutuKoy("oz-k oz-btn oz-hepsi", r.tumunu_al, true); tum.textContent = "TÜMÜNÜ AL (F8)"; tum.style.fontSize = "16px"; p.appendChild(tum);
  kutu.appendChild(p);
  if (r.tasma) { const u = el("div", "oz-uyari", "Alt kontrollere kumandayı kaydırarak ulaşabilirsiniz.");
    u.style.position = "absolute"; u.style.left = "8px"; u.style.bottom = "4px"; u.style.background = "#fff"; u.style.padding = "2px 6px"; kutu.appendChild(u); }
}

// ---- Kelebek penceresi (KelebekForm'un yerlesimi; duzenlenmez, yalnizca gosterilir)
function kelebekBoya(kutu, liste = planKelebekler()) {
  kutu.innerHTML = "";
  if (!liste.length) {
    kutu.style.height = ""; kutu.style.width = "";
    kutu.innerHTML = '<div class="muted small" style="padding:14px">Uygulamaya kelebek eklenmedi. Aşağıdaki <strong>Kelebekler</strong> bölümünden ekleyince KELEBEK penceresi burada görünür.</div>';
    return;
  }
  if (UYG.kelSecili >= liste.length) UYG.kelSecili = 0;
  const secili = liste[UYG.kelSecili], alan = Math.max(...liste.map(k => (k.pencereler || []).length * 46 + (k.yazi ? 184 : k.foto ? 72 : 0)));
  const W = secili.resim ? 1474 : 1010, H = Math.max(430, 270 + alan), olcek = olcekHesapla(kutu, W, H);
  kutu.style.height = Math.ceil(H * olcek) + "px"; kutu.style.width = Math.ceil(W * olcek) + "px";
  const p = el("div", "oz-pencere"); p.style.width = W + "px"; p.style.height = H + "px"; p.style.transform = `scale(${olcek})`; p.style.background = "#e0ffff";
  const koy = (cls, x, y, w, h, metin) => { const d = el("div", cls, metin); d.style.cssText += `;position:absolute;left:${x}px;top:${y}px;width:${w}px;height:${h}px`; p.appendChild(d); return d; };
  koy("oz-serit", 12, 10, 260, 24, "KELEBEKLER");
  if (secili.resim) {
    koy("oz-serit", 1020, 10, 440, 24, "ÖNİZLEME");
    const r = koy("oz-resim", 1020, 34, 440, 248, ""); const img = el("img"); img.src = resimAdresi(secili.resim); img.alt = "Kelebek sahnesinin önizleme resmi"; r.appendChild(img);
  }
  const lb = koy("oz-zebra", 12, 34, 260, H - 46, ""); lb.style.overflow = "auto";
  liste.forEach((k, i) => { const d = el("div", i === UYG.kelSecili ? "sec" : null, k.etiket); d.title = k.sahne || k.anahtar; d.onclick = () => { UYG.kelSecili = i; onizlemeBoya(); }; lb.appendChild(d); });
  koy("oz-yayin", 288, 10, 702, 26, " YAYINDAKİ: -");
  const n = (secili.pencereler || []).length;
  const bilgi = koy("oz-k oz-lbl", 288, 36, 700, 20, `${secili.adet || n} pencere  ·  ${n ? "" : "Yazı alanı yok  ·  "}${secili.sahne || "(yol yok)"}`); bilgi.style.fontWeight = "400"; bilgi.style.color = "#666"; bilgi.style.fontSize = "12px";
  if (n) {
    koy("oz-serit", 320, 66, 270, 24, "PENCERE  /  İSİM");
    koy("oz-serit", 598, 66, 392, 24, "ÜNVAN");
  }
  for (let i = 0; i < n; i++) {
    const y = 94 + i * 46, titrVar = secili.pencereler[i].titr;
    const no = koy("oz-k oz-lbl", 288, y + 4, 28, 26, (i + 1) + "."); no.style.fontSize = "16px";
    const isim = koy("oz-k oz-kutu", 320, y, 270, 30, "isim  ▾"), titr = koy("oz-k oz-kutu", 598, y, 320, 30, titrVar ? "ünvan" : "");
    koy("oz-k oz-btn", 926, y, 64, 30, "SİL");
    if (!titrVar) titr.style.opacity = ".35";
    isim.style.color = titr.style.color = "#888";
  }
  const y = 94 + n * 46;
  if (secili.yazi) {
    koy("oz-serit", 320, y, 670, 24, "AÇIKLAMA");
    if (secili.aciklama_isim) koy("oz-k oz-kutu", 320, y + 30, 270, 28, "Açıklama sahibinin adı");
    if (secili.aciklama_titr) koy("oz-k oz-kutu", 598, y + 30, 392, 28, "Açıklama sahibinin ünvanı");
    koy("oz-k oz-kutu", 320, y + 64, 670, 108, "Açıklama metni");
  } else if (secili.foto) {
    koy("oz-serit", 320, y, 670, 24, "TELEFON FOTOĞRAFI");
    koy("oz-k oz-kutu", 320, y + 30, 550, 28, "Fotoğraf dosyasının yolu");
    koy("oz-k oz-btn", 878, y + 29, 112, 28, "GÖZAT");
  }
  const by = y + (secili.yazi ? 184 : secili.foto ? 72 : 0) + 14;
  koy("oz-k oz-btn", 320, by, 150, 60, "VER").style.background = OZ_RENK.LimeGreen;
  koy("oz-k oz-btn", 478, by, 110, 60, "AL").style.background = "#c0c0c0";
  if (n || secili.yazi || secili.foto) {
    koy("oz-k oz-btn", 598, by, 200, 60, secili.yazi || secili.foto ? "VERİ GÜNCELLE" : "İSİM / ÜNVAN GÜNCELLE");
    koy("oz-k oz-btn", 806, by, 184, 60, "TÜMÜNÜ SİL");
  }
  if (secili.isim_in && secili.isim_out) koy("oz-k oz-btn", 320, by + 68, 268, 48, "İSİM VER").style.background = OZ_RENK.LimeGreen;
  if (secili.isim_in && secili.isim_out && secili.titr_in && secili.titr_out) koy("oz-k oz-btn", 598, by + 68, 268, 48, "İSİM + ÜNVAN VER").style.background = OZ_RENK.LimeGreen;
  const akis = secili.yazi ? "VER: açıklama ve metin · İSİM VER: pencere isimleri · AL: BASA_CEK" :
      secili.foto ? "VER: isim, ünvan ve fotoğraf · AL: BASA_CEK" :
      { duz: "VER: yazılar gönderilir, sahne arka katmana konur · AL: katman boşaltılır", stage: "VER: sahne katmana konur, bütün animasyon baştan oynar · AL: başa sar, katmanı boşalt",
                 director: "VER: BASA_CEK, katmana koy, IN · AL: BASA_CEK · isimler ayrı butonla girer" }[secili.akis] || "";
  const ak = koy("oz-k oz-lbl", 288, H - 26, 700, 20, akis); ak.style.fontWeight = "400"; ak.style.fontSize = "12px"; ak.style.color = "#555";
  kutu.appendChild(p);
  const satir = lb.children[UYG.kelSecili];
  if (satir) lb.scrollTop = Math.max(0, satir.offsetTop - lb.clientHeight / 2);
}

function gorunumSec(g) { UYG.gorunum = g; UYG.secim = new Set(); onizlemeBoya(); }
function tamEkran(ac) { UYG.buyuk = ac; onizlemeBoya(); }

// ---- tasarimci islemleri
function tasKalem(c) {
  if (!c.kalem || !UYG.liste) return null;
  const [g, a] = c.kalem;
  return UYG.liste.kalemler.find(x => x.secili && x.grup === g && (g === "ozel" ? x.veri.kod === a : x.veri.anahtar === a)) || null;
}

function tasBasla(ev, c, olcek, r) {
  ev.preventDefault(); ev.stopPropagation();
  if (ev.target.classList.contains("oz-yaz")) return;
  if (ev.ctrlKey) { UYG.secim.has(c.ad) ? UYG.secim.delete(c.ad) : UYG.secim.add(c.ad); UYG.birincil = c.ad; tasSecimGoster(); return; }
  const boyut = ev.target.classList.contains("oz-tutamac");
  const birincilDegisti = UYG.birincil !== c.ad;
  UYG.birincil = c.ad;   // Duzenle paneli tiklanan kontrolu gosterir (ailesi birlikte secili olsa da)
  if (!UYG.secim.has(c.ad)) {
    // Bir kalemin butonu suruklenince AL'i, yazi kutusu ve diger parcalari da birlikte gelir; Alt basiliyken yalnizca o kontrol
    const aile = tasAile(c.ad);
    UYG.secim = new Set(ev.altKey || boyut || !aile ? [c.ad] : r.kontroller.filter(k => tasAile(k.ad) === aile).map(k => k.ad));
    tasSecimGoster();
  }
  const sx = ev.clientX, sy = ev.clientY;
  const bas = r.kontroller.filter(k => UYG.secim.has(k.ad)).map(k => ({ k, x: k.x, y: k.y, w: k.w, h: k.h, d: document.querySelector(`.oz-k[data-ad="${k.ad}"]`) }));
  const diger = r.kontroller.filter(k => !UYG.secim.has(k.ad));
  const kum = document.querySelector("#uOnizleme .oz-kumanda");
  const kutu0 = { x: Math.min(...bas.map(b => b.x)), y: Math.min(...bas.map(b => b.y)), r: Math.max(...bas.map(b => b.x + b.w)), b: Math.max(...bas.map(b => b.y + b.h)) };
  const sinirla = (v, a, b) => Math.max(a, Math.min(b, v));
  const kilavuzSil = () => kum && kum.querySelectorAll(".oz-kilavuz").forEach(x => x.remove());
  // Yapisma: secimin kenarlari diger kontrollerin kenarlarina 6 px yaklasinca oraya oturur ve pembe kilavuz cizilir
  const yapis = (konumlar, adaylar) => {
    let en = null;
    konumlar.forEach(v => adaylar.forEach(a => { const f = a - v; if (Math.abs(f) <= TAS_YAPIS && (en === null || Math.abs(f) < Math.abs(en.f))) en = { f, a }; }));
    return en;
  };
  let oynadi = false;
  const mv = e => {
    let dx = Math.round((e.clientX - sx) / olcek / TAS_IZGARA) * TAS_IZGARA, dy = Math.round((e.clientY - sy) / olcek / TAS_IZGARA) * TAS_IZGARA;
    if (dx || dy) oynadi = true;
    kilavuzSil();
    if (!boyut) {
      dx = sinirla(dx, -kutu0.x, r.kumanda.w - kutu0.r); dy = sinirla(dy, TAS_UST - kutu0.y, TAS_ALT - kutu0.b);
      if (!e.shiftKey && kum) {
        const yx = yapis([kutu0.x + dx, kutu0.r + dx], diger.flatMap(k => [k.x, k.x + k.w]));
        const yy = yapis([kutu0.y + dy, kutu0.b + dy], diger.flatMap(k => [k.y, k.y + k.h]));
        if (yx) { dx += yx.f; const g = el("div", "oz-kilavuz"); g.style.cssText = `left:${yx.a}px;top:0;width:1px;height:100%`; kum.appendChild(g); }
        if (yy) { dy += yy.f; const g = el("div", "oz-kilavuz"); g.style.cssText = `top:${yy.a}px;left:0;height:1px;width:100%`; kum.appendChild(g); }
      }
    }
    bas.forEach(b => {
      if (boyut) { b.k.w = sinirla(b.w + dx, 24, r.kumanda.w - b.k.x); b.k.h = sinirla(b.h + dy, 18, TAS_ALT - b.k.y); }
      else { b.k.x = b.x + dx; b.k.y = b.y + dy; }
      if (b.d) { b.d.style.left = b.k.x + "px"; b.d.style.top = b.k.y + "px"; b.d.style.width = b.k.w + "px"; b.d.style.height = b.k.h + "px"; }
    });
  };
  const up = () => {
    window.removeEventListener("pointermove", mv);
    kilavuzSil();
    if (oynadi) { bas.forEach(b => { UYG.yerlesim[b.k.ad] = { x: b.k.x, y: b.k.y, w: b.k.w, h: b.k.h }; }); onizlemeIste(); }
    else tasSecimGoster();   // yeniden cizme: kontrol degisirse ikinci tik baska ogeye gider ve cift tik hic olusmaz
  };
  if (birincilDegisti) ozellikCiz();
  window.addEventListener("pointermove", mv);
  window.addEventListener("pointerup", up, { once: true });
}

/** Secimi yerinde gosterir (ogeleri yeniden olusturmadan): cerceve ve boyut tutamaci. */
function tasSecimGoster() {
  document.querySelectorAll("#uOnizleme .oz-k").forEach(d => {
    const secili = UYG.secim.has(d.dataset.ad);
    d.classList.toggle("oz-secim", secili);
    const t = d.querySelector(":scope > .oz-tutamac");
    if (secili && !t) d.appendChild(el("div", "oz-tutamac"));
    if (!secili && t) t.remove();
  });
  aracGuncelle();
  if (UYG.secim.size) yanSec("ozellik");
  ozellikCiz();
}

/** Kontrolun ait oldugu kalem (VER + AL + kutu ...): "ozel:spikerkj" gibi. Kaleme ait degilse null. */
function tasAile(ad) {
  const m = /^(?:btn|txt|lbl|cmb|cbx)_(ozel|oge|ogekj|ogeoto|ogegrup)_(.+?)(?:_ver|_al|_gozat)?$/.exec(ad);
  return m ? ({ ogekj: "oge", ogeoto: "oge" }[m[1]] || m[1]) + ":" + m[2] : null;
}

/** Cift tik: butonun yazisi yerinde duzenlenir (Enter: kaydet, Esc: vazgec). */
function tasAdlandir(c) {
  // Plandaki bir kalemin butonuysa (bant, kulakcik, ozel, oge) kalemin etiketi; degilse o kontrolun kendi yazisi (plan.yazilar)
  const x = tasKalem(c), d = document.querySelector(`.oz-k[data-ad="${c.ad}"]`);
  if (!d) return;
  if (!x && (c.tur === "DataGridView" || c.tur === "ComboBox")) { toast("Bu kontrolün yazısı uygulama çalışırken dolar; burada değiştirilemez.", true); return; }
  UYG.yazilar = UYG.yazilar || {};
  const g = document.createElement("input");
  g.value = x ? x.veri.etiket : (c.metin || "").split(String.fromCharCode(10)).join(" "); g.className = "oz-yaz";
  g.style.cssText = "position:absolute;left:0;top:0;width:100%;height:100%;box-sizing:border-box;font:inherit;text-align:center;border:2px solid #1e6bff;z-index:20";
  let bitti = false;
  const kaydet = ok => {
    if (bitti) return; bitti = true;
    const v = g.value.trim();
    if (ok && v) { if (x) x.veri.etiket = v.toLocaleUpperCase("tr-TR"); else UYG.yazilar[c.ad] = v; }
    uygCiz();
  };
  g.onkeydown = e => { e.stopPropagation(); if (e.key === "Enter") kaydet(true); if (e.key === "Escape") kaydet(false); };
  g.onblur = () => kaydet(true);
  g.onpointerdown = e => e.stopPropagation();
  d.appendChild(g); g.focus(); g.select();
}

// ---- sag panel: sekmeler ve DUZENLE (secili kontrolun ozellikleri)
function yanSec(ad) {
  document.querySelectorAll(".rj-sekme .seg-b").forEach(b => b.classList.toggle("active", b.dataset.yan === ad));
  [["ozellik", "yanOzellik"], ["kalem", "yanKalem"], ["kelebek", "yanKelebek"], ["not", "yanNot"]].forEach(([k, id]) => ($("#" + id).hidden = k !== ad));
}

const TUR_ADI = { Button: "Buton", CheckBox: "Seçim", Label: "Etiket", TextBox: "Yazı kutusu", ComboBox: "Açılır liste", DataGridView: "Liste" };

function ozellikCiz() {
  const kutu = $("#yanOzellik"); if (!kutu) return;
  if (kutu.contains(document.activeElement) && document.activeElement.tagName === "INPUT" && document.activeElement.type !== "checkbox") return;   // yazarken bozma
  kutu.innerHTML = "";
  const yardim = (baslik, satirlar) => { const d = el("div", "oz-yardim"); d.appendChild(el("b", null, baslik)); const u = el("ul"); satirlar.forEach(t => u.appendChild(el("li", null, t))); d.appendChild(u); kutu.appendChild(d); };
  if (!UYG.liste) { kutu.appendChild(el("div", "muted small", "Önce bir sahne yükleyin.")); return; }
  if (UYG.gorunum === "kelebek") {
    yardim("Kelebek penceresi", ["Bu görünüm yalnızca gösterir; düzenlenmez.", "Kelebek eklemek ya da çıkarmak için yukarıdaki Kelebekler sekmesini kullanın.", "Listeden bir kelebeğe tıklayınca pencere sayısı ona göre değişir."]);
    return;
  }
  const sec = [...(UYG.secim || [])].map(a => ozSon && ozSon.kontroller.find(k => k.ad === a)).filter(Boolean);
  sec.sort((a, b) => (b.ad === UYG.birincil) - (a.ad === UYG.birincil));   // tiklanan kontrol basta
  if (!sec.length) {
    yardim("Nasıl düzenlenir", ["Soldaki panelde bir butona tıklayın; yazısı, yeri ve boyutu burada açılır.", "Sürükleyerek taşıyın. VER butonu AL'ı ve kutusuyla birlikte gelir.",
      "Birden çok kontrol seçmek için Ctrl basılıyken tıklayın; hizalama düğmeleri burada çıkar.", "Bir butonu panelden çıkarmak için seçip \"Panelden kaldır\"a basın. Geri eklemek için Butonlar sekmesi.",
      "Yanlış bir şey yaparsanız Geri al (Ctrl+Z)."]);
    return;
  }
  const c = sec[0], kalem = tasKalem(c), aile = tasAile(c.ad), ayniAile = aile && sec.every(k => tasAile(k.ad) === aile);
  const tekil = sec.length === 1 || ayniAile;
  kutu.appendChild(el("div", "oz-baslik", tekil ? (TUR_ADI[c.tur] || c.tur) + (c.metin ? ": " + c.metin.split(String.fromCharCode(10)).join(" ") : "") : sec.length + " kontrol seçili"));
  kutu.appendChild(el("div", "oz-alt", tekil ? c.ad + (sec.length > 1 ? "  (+ " + (sec.length - 1) + " parçası birlikte seçili)" : "") : sec.map(k => k.ad).join(", ")));

  const form = el("div", "oz-form");
  const alan = (etiket, deger, tam, tip) => {
    const l = el("label", "fl" + (tam ? " tam" : "")); l.appendChild(document.createTextNode(etiket));
    const g = el("input", "input"); g.type = tip || "text"; g.value = deger; if (tip === "number") g.step = TAS_IZGARA;
    l.appendChild(g); form.appendChild(l); return g;
  };
  const yaziDuzenlenir = tekil && c.tur !== "DataGridView" && c.tur !== "ComboBox";
  if (yaziDuzenlenir) {
    const g = alan("Yazı", kalem ? kalem.veri.etiket : (c.metin || "").split(String.fromCharCode(10)).join(" "), true);
    g.onchange = () => {
      const v = g.value.trim(); if (!v) return;
      if (kalem) kalem.veri.etiket = v.toLocaleUpperCase("tr-TR"); else { UYG.yazilar = UYG.yazilar || {}; UYG.yazilar[c.ad] = v; }
      g.blur(); uygCiz();
    };
    g.onkeydown = e => { e.stopPropagation(); if (e.key === "Enter") g.onchange(); };
  }
  // konum: secimin tamami birlikte kayar; boyut: yalnizca tiklanan kontrol
  const uygula = (anahtar, deger) => {
    if (!Number.isFinite(deger)) return;
    UYG.yerlesim = UYG.yerlesim || {};
    if (anahtar === "x" || anahtar === "y") {
      const fark = deger - c[anahtar];
      sec.forEach(k => { k[anahtar] += fark; });
    } else c[anahtar] = Math.max(anahtar === "w" ? 24 : 18, deger);
    sec.forEach(k => {
      k.x = Math.max(0, Math.min(ozSon.kumanda.w - k.w, k.x)); k.y = Math.max(TAS_UST, Math.min(TAS_ALT - k.h, k.y));
      UYG.yerlesim[k.ad] = { x: k.x, y: k.y, w: k.w, h: k.h };
    });
    onizlemeBoya(); onizlemeIste();
  };
  [["Soldan (X)", "x"], ["Üstten (Y)", "y"], ["Genişlik", "w"], ["Yükseklik", "h"]].forEach(([etiket, a]) => {
    if (!tekil && (a === "w" || a === "h")) return;
    const g = alan(etiket, c[a], false, "number");
    g.onchange = () => { const v = parseInt(g.value, 10); g.blur(); uygula(a, v); };
    g.onkeydown = e => { e.stopPropagation(); if (e.key === "Enter") g.onchange(); };
  });
  kutu.appendChild(form);

  if (sec.length > 1 && !ayniAile) {
    kutu.appendChild(el("div", "muted small", "Hizala (boyut eşitlemede ilk seçilen ölçü alınır)"));
    const h = el("div", "oz-hiza");
    [["sol", "Sola"], ["sag", "Sağa"], ["ust", "Üste"], ["alt", "Alta"], ["gen", "Aynı genişlik"], ["yuk", "Aynı yükseklik"], ["yatay", "Eşit aralık"]].forEach(([tip, ad]) => {
      const b = el("button", "btn", ad); b.type = "button"; b.onclick = () => hizala(tip); h.appendChild(b);
    });
    kutu.appendChild(h);
  }

  if (tekil && kalem && kalemKimlik(kalem)) cakismaCiz(kutu, kalem);

  const dugmeler = el("div", "oz-dugme");
  const elleVar = sec.some(k => (UYG.yerlesim || {})[k.ad]) || sec.some(k => (UYG.yazilar || {})[k.ad]);
  const oto = el("button", "btn", "Otomatik yerine döndür"); oto.type = "button"; oto.disabled = !elleVar;
  oto.onclick = () => { sec.forEach(k => { delete UYG.yerlesim[k.ad]; if (UYG.yazilar) delete UYG.yazilar[k.ad]; }); onizlemeIste(); };
  dugmeler.appendChild(oto);
  const kaldirilacak = sec.map(tasKalem).filter(x => x && !(x.grup === "bant" && x.veri.anahtar === ""));
  if (kaldirilacak.length) {
    const sil = el("button", "btn sil", "Panelden kaldır"); sil.type = "button";
    sil.onclick = () => { kaldirilacak.forEach(x => (x.secili = false)); UYG.secim = new Set(); uygCiz(); toast("Kaldırıldı. Geri eklemek için Butonlar sekmesi ya da Geri al."); };
    dugmeler.appendChild(sil);
  }
  kutu.appendChild(dugmeler);
  if (tekil && !kalem && c.tur === "Button") kutu.appendChild(el("div", "muted small", "Bu buton şablonun sabit parçasıdır; kaldırılamaz, taşınıp boyutlandırılabilir ve yazısı değiştirilebilir."));
  if (!yaziDuzenlenir && tekil) kutu.appendChild(el("div", "muted small", "Bu kontrolün içeriği uygulama çalışırken dolar; burada yalnızca yeri ve boyutu ayarlanır."));
}

// ---- ust uste binenler: biri verilirken oburu ekrandaysa once o alinir (plan: ozeller / ogeler[].cakisir)
function kalemKimlik(x) {
  return x.grup === "bant" ? "bant" : x.grup === "ozel" ? "ozel:" + x.veri.kod : x.grup === "oge" ? "oge:" + x.veri.anahtar : null;
}
function cakisiyor(a, b) {
  return (a.veri.cakisir || []).includes(kalemKimlik(b)) || (b.veri.cakisir || []).includes(kalemKimlik(a));
}
/** Cift tek yerde tutulur: bant olmayan kalemde (iki taraf da bant degilse ilkinde). */
function cakismaAyarla(a, b, ac) {
  const ka = kalemKimlik(a), kb = kalemKimlik(b);
  const sil = (x, k) => { if (x.veri.cakisir) { x.veri.cakisir = x.veri.cakisir.filter(v => v !== k); if (!x.veri.cakisir.length) delete x.veri.cakisir; } };
  // bant kimligi ortaktir: butun bant kalemlerinden silinmez, yalnizca karsi taraftan
  if (a.grup !== "bant") sil(a, kb);
  if (b.grup !== "bant") sil(b, ka);
  if (!ac) return;
  const [tutan, diger] = a.grup !== "bant" ? [a, kb] : [b, ka];
  tutan.veri.cakisir = (tutan.veri.cakisir || []).concat([diger]);
}
function cakismaCiz(kutu, kalem) {
  const benBant = kalem.grup === "bant";
  const adaylar = [];
  if (!benBant) adaylar.push({ ad: "Alt bant (TEKLİ / ÇİFTLİ KJ)", x: UYG.liste.kalemler.find(k => k.secili && k.grup === "bant") });
  UYG.liste.kalemler.filter(k => k.secili && k !== kalem && (k.grup === "ozel" || k.grup === "oge"))
    .forEach(k => adaylar.push({ ad: k.veri.etiket, x: k }));
  const liste = adaylar.filter(a => a.x);
  if (!liste.length) return;
  const d = el("div", "oz-cak");
  d.appendChild(el("b", null, "Ekranda üst üste biniyorsa"));
  d.appendChild(el("div", "muted small", (benBant ? "Alt bant" : kalem.veri.etiket) + " verilirken aşağıda işaretli grafik ekrandaysa önce o alınır, sonra bu girer. Tersi de geçerlidir."));
  liste.forEach(a => {
    const l = el("label", "oz-cak-s"), c = el("input"); c.type = "checkbox"; c.checked = cakisiyor(kalem, a.x);
    c.onchange = () => { gecmisIzle(); cakismaAyarla(kalem, a.x, c.checked); };
    l.appendChild(c); l.appendChild(el("span", null, a.ad)); d.appendChild(l);
  });
  kutu.appendChild(d);
}

/** Hizalama: secili kontroller (en az iki). Boyut esitlemede ilk secilen olcu alinir. */
function hizala(tip) {
  if (!ozSon || UYG.gorunum !== "kj") return;
  const adlar = [...UYG.secim], sec = adlar.map(a => ozSon.kontroller.find(k => k.ad === a)).filter(Boolean);
  if (sec.length < 2) { toast("Hizalamak için en az iki kontrol seçin (Ctrl + tık).", true); return; }
  const ilk = sec[0], sol = Math.min(...sec.map(k => k.x)), sag = Math.max(...sec.map(k => k.x + k.w)), ust = Math.min(...sec.map(k => k.y)), alt = Math.max(...sec.map(k => k.y + k.h));
  if (tip === "yatay") {
    const sirali = [...sec].sort((a, b) => a.x - b.x), bosluk = (sag - sol - sirali.reduce((t, k) => t + k.w, 0)) / (sirali.length - 1);
    let x = sol; sirali.forEach(k => { k.x = Math.round(x / TAS_IZGARA) * TAS_IZGARA; x += k.w + bosluk; });
  } else sec.forEach(k => {
    if (tip === "sol") k.x = sol; if (tip === "sag") k.x = sag - k.w; if (tip === "ust") k.y = ust; if (tip === "alt") k.y = alt - k.h;
    if (tip === "gen") k.w = ilk.w; if (tip === "yuk") k.h = ilk.h;
    k.x = Math.max(0, Math.min(ozSon.kumanda.w - k.w, k.x)); k.y = Math.max(TAS_UST, Math.min(TAS_ALT - k.h, k.y));
  });
  sec.forEach(k => { UYG.yerlesim[k.ad] = { x: k.x, y: k.y, w: k.w, h: k.h }; });
  onizlemeBoya(); onizlemeIste();
}

document.addEventListener("keydown", e => {
  if (!$("#uyg") || $("#uyg").hidden || /INPUT|TEXTAREA|SELECT/.test(e.target.tagName)) return;
  if (e.ctrlKey && !e.shiftKey && e.key.toLowerCase() === "z") { e.preventDefault(); geriAl(); return; }
  if (e.ctrlKey && (e.key.toLowerCase() === "y" || (e.shiftKey && e.key.toLowerCase() === "z"))) { e.preventDefault(); yinele(); return; }
  if (e.key === "Escape") { if (UYG.buyuk) tamEkran(false); else if (UYG.secim.size) { UYG.secim = new Set(); tasSecimGoster(); } return; }
  if (!ozSon || UYG.gorunum !== "kj") return;
  const sec = ozSon.kontroller.filter(k => UYG.secim.has(k.ad));
  if (!sec.length) return;
  if (e.key === "Delete") {
    const kalemler = sec.map(tasKalem).filter(Boolean);
    if (!kalemler.length) { toast("Seçili kontrol plandaki bir kalemin ana butonu değil. Kaldırmak için o kalemin VER butonunu seçin.", true); return; }
    kalemler.forEach(x => { if (!(x.grup === "bant" && x.veri.anahtar === "")) x.secili = false; });
    UYG.secim = new Set(); uygCiz(); e.preventDefault(); return;
  }
  const ok = { ArrowLeft: [-TAS_IZGARA, 0], ArrowRight: [TAS_IZGARA, 0], ArrowUp: [0, -TAS_IZGARA], ArrowDown: [0, TAS_IZGARA] }[e.key];
  if (!ok) return;
  e.preventDefault();
  sec.forEach(k => {
    k.x = Math.max(0, Math.min(ozSon.kumanda.w - k.w, k.x + ok[0])); k.y = Math.max(TAS_UST, Math.min(TAS_ALT - k.h, k.y + ok[1]));
    UYG.yerlesim[k.ad] = { x: k.x, y: k.y, w: k.w, h: k.h };
  });
  onizlemeBoya(); onizlemeIste();
});

window.addEventListener("resize", () => onizlemeBoya());
document.addEventListener("input", e => { if (e.target.closest && e.target.closest("#uyg")) onizlemeIste(); });
document.addEventListener("change", e => { if (e.target.closest && e.target.closest("#uyg")) onizlemeIste(); });

// ---------------------------------------------------------------- plan + uretim
function planKur() {
  const sec = UYG.liste.kalemler.filter(x => x.secili);
  const al = (g) => sec.filter(x => x.grup === g).map(x => Object.assign({}, x.veri));
  const plan = { bantlar: al("bant"), kulakciklar: al("kulakcik"), ozeller: al("ozel"), ogeler: al("oge") };
  if (!plan.bantlar.some(b => b.anahtar === "")) throw new Error("Ana bant seçilmemiş. BANT bölümünde normal bandın satırındaki \"ana bant\" seçeneğini işaretleyin.");
  const anah = plan.bantlar.map(b => b.anahtar);
  if (new Set(anah).size !== anah.length) throw new Error("Aynı bant iki kez seçilmiş: " + anah.filter((a, i) => anah.indexOf(a) !== i).join(", "));
  if ([...plan.bantlar, ...plan.kulakciklar, ...plan.ozeller, ...plan.ogeler].some(x => !String(x.etiket).trim()))
    throw new Error("Boş etiket var.");
  const kodlar = new Set(plan.bantlar.flatMap(b => [b.tek, b.cift, b.alt_satir].filter(Boolean)).concat(plan.ozeller.map(o => o.kod)));
  plan.turler = UYG.liste.turler.filter(t => kodlar.has(t.kod)).map(t => { const c = Object.assign({}, t); delete c._gecerli; return c; });
  return plan;
}

function rejiHazirla(kayit) {
  const secim = $("#uRejiMod");
  secim.value = "koru";
  secim.options[0].text = UYG.mod === "guncelle" ? "Plandaki kuralları koru" : "Sahnenin önerilerini kullan";
  secim.options[2].hidden = !kayit;
  secim.options[3].hidden = UYG.mod !== "guncelle";
  $("#uRejiDosya").value = "";
  secim.onchange = () => {
    $("#uRejiSec").hidden = secim.value !== "dosya";
    $("#uRejiBilgi").textContent = secim.value === "dosya"
      ? "Dosyadaki kurallar üretim sırasında plana kopyalanır ve önceki reji kurallarının yerini alır."
      : secim.value === "sifirla" ? "Güncellemede plandaki özel reji kuralları kaldırılır."
      : secim.value === "analiz" ? "Önceki reji ayarları ve sayfaların yerini açık sahnenin kuralları ve Sorular bölümündeki seçimler alır."
      : kayit ? "Kaydedilmiş kurallar korunur." : "Grafik türleri sahnenin yapısına göre belirlenir.";
  };
  secim.onchange();
}

async function rejiEkle(plan) {
  const mod = $("#uRejiMod").value;
  if (mod === "sifirla") plan.reji = {};
  if (mod !== "dosya") return;
  const dosya = $("#uRejiDosya").files[0];
  if (!dosya) { ayrintiAc(true); throw new Error("Reji kuralları için bir JSON dosyası seçin."); }
  try { plan.reji = JSON.parse(await dosya.text()); }
  catch { ayrintiAc(true); throw new Error("Reji dosyası JSON olarak okunamadı."); }
}

async function uret() {
  try {
    if (!UYG.liste) throw new Error("Önce bir sahne yükleyin.");
    sahneYoluDuzelt();
    const sahne = $("#uSahne").value.trim();
    if (!sahne.startsWith("/")) throw new Error("KJ sahnesinin Graphic Hub yolunu yazın (/ ile başlar).");
    const plan = planKur();
    await rejiEkle(plan);
    plan.sahne = sahne; plan.kelebek_klasoru = kelebekKlasoru($("#uKelebek").value);
    plan.kelebekler = kelebekPlan(plan.kelebek_klasoru);
    projeEkleri(plan);
    plan.yerlesim = UYG.yerlesim || {};
    plan.yazilar = UYG.yazilar || {};
    let hedef, guncelle = UYG.mod === "guncelle";
    if (guncelle) {
      hedef = $("#uMevcut").value; if (!hedef) throw new Error("Güncellenecek uygulamayı seçin.");
      plan.uygulama = UYG.meta.uygulama; plan.namespace = UYG.meta.namespace;
    } else {
      plan.uygulama = $("#uAd").value.trim(); if (!plan.uygulama) throw new Error("Uygulama adını yazın.");
      const konum=await api("/api/uygulama/hedef",{ad:plan.uygulama});
      hedef=UYG.hedefElle ? $("#uHedef").value.trim() : konum.hedef;
      if (!hedef) throw new Error("Klasörü yazın.");
      plan.namespace=konum.namespace;
    }
    await api("/api/uygulama/uret", { plan, hedef, guncelle, reji_yenile: $("#uRejiMod").value === "analiz" });
    $("#uDurum").textContent="Uygulama oluşturuluyor…";
    $("#uSonuc").dataset.durum="bekle"; $("#uLogDetay").open=false;
    $("#btnUret").disabled = true; $("#uSonuc").hidden = false; $("#uSonucBtn").hidden = true; $("#uLog").textContent = "";
    clearInterval(UYG.izle); UYG.izle = setInterval(durumIzle, 700);
  } catch (e) {
    toast(e.message, true);
    if (/Graphic Hub|Klasör/.test(e.message)) { ayrintiAc(true); ($("#uSahne").value.trim().startsWith("/") ? $("#uHedef") : $("#uSahne")).focus(); }
    else if (/adını/.test(e.message)) $("#uAd").focus();
  }
}

/** Klasor ve sahne yolu: cogu zaman kendiliginden dolar, bu yuzden kapali durur. */
function ayrintiAc(ac) {
  $("#rjAyrinti").hidden = !ac;
  $("#btnAyrinti").classList.toggle("acik", ac);
}

async function durumIzle() {
  const d = await api("/api/uygulama/durum").catch(() => null);
  if (!d) return;
  $("#uLog").textContent = d.satirlar.join("\n") + (d.calisiyor ? "\n… derleniyor" : "");
  if (d.calisiyor) return;
  clearInterval(UYG.izle); UYG.izle=null; $("#btnUret").disabled = false;
  UYG.sonHedef = d.hedef;
  $("#uSonucBtn").hidden = !d.ok;
  $("#btnCozum").hidden = !d.cozum;
  $("#uSonuc").dataset.durum=d.ok?"ok":"hata";
  $("#uLogDetay").open=!d.ok;
  $("#uDurum").textContent=d.ok?"Uygulama hazır. Çevrimdışı denemek için çıktı klasöründeki Prova_Ac.bat dosyasını aç.":"Uygulama oluşturulamadı. Derleme ayrıntılarını kontrol et.";
  toast(d.ok ? "Hazır: uygulama derlendi" : "Üretim ya da derleme başarısız, kayda bakın", !d.ok);
  if (d.ok) { UYG.sahneDamga = null; if (UYG.mod === "yeni") { UYG.mod = "guncelle"; await uygYukle(); mevcutSec(d.hedef); await mevcutKontrol(); } else await mevcutKontrol(); }
}

/** Listede yoksa (repos disinda bir klasor) secenek olarak ekler ve secer. */
function mevcutSec(hedef) {
  const sel = $("#uMevcut");
  if (![...sel.options].some(o => o.value === hedef)) {
    if (sel.options.length === 1 && !sel.options[0].value) sel.innerHTML = "";
    const o = el("option", null, hedef.split(/[\\/]/).pop() + "  ·  " + hedef); o.value = hedef; sel.appendChild(o);
  }
  sel.value = hedef;
}

// ---------------------------------------------------------------- olaylar
document.querySelectorAll(".rj-mod .seg-b").forEach(b => b.onclick = () => modDegistir(b.dataset.mod));
$("#uMevcut").onchange = mevcutKontrol;
$("#uMevcutYol").onkeydown = (e) => { const v = $("#uMevcutYol").value.trim(); if (e.key === "Enter" && v) { mevcutSec(v); mevcutKontrol(); } };
let adT;
$("#uAd").oninput = () => {
  clearTimeout(adT);
  adT=setTimeout(async()=>{
    const ad=$("#uAd").value.trim();
    if (UYG.hedefElle) return;
    try {
      const yol=ad ? (await api("/api/uygulama/hedef",{ad})).hedef : "";
      if (!UYG.hedefElle && ad===$("#uAd").value.trim()) { $("#uHedef").value=yol; uygulamaOzeti(); }
    } catch(e) { toast(e.message,true); }
  },180);
};
$("#uHedef").oninput=()=>{UYG.hedefElle=!!$("#uHedef").value.trim(); uygulamaOzeti();};
$("#btnUret").onclick = uret;
$("#btnAyrinti").onclick = () => ayrintiAc($("#rjAyrinti").hidden);
$("#uSahne").onblur = sahneYoluDuzelt;
$("#uKelebek").addEventListener("input", () => kelebekCiz());
$("#tGeri").onclick = geriAl;
$("#tIleri").onclick = yinele;
$("#tOto").onclick = () => { UYG.yerlesim = {}; UYG.yazilar = {}; UYG.secim = new Set(); onizlemeIste(); };
$("#tTam").onclick = () => tamEkran(!UYG.buyuk);
$("#gorKj").onclick = () => gorunumSec("kj");
$("#gorKelebek").onclick = () => gorunumSec("kelebek");
document.querySelectorAll(".rj-sekme .seg-b").forEach(b => (b.onclick = () => yanSec(b.dataset.yan)));
$("#btnKlasor").onclick = () => api("/api/uygulama/ac?what=klasor&hedef=" + encodeURIComponent(UYG.sonHedef || "")).catch(e => toast(e.message, true));
$("#btnCozum").onclick = () => api("/api/uygulama/ac?what=cozum&hedef=" + encodeURIComponent(UYG.sonHedef || "")).catch(e => toast(e.message, true));
