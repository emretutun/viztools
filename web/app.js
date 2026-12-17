/* viztools web arayuzu */
const $ = (s) => document.querySelector(s);
const el = (tag, cls, text) => { const e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };

let MODEL = null, TAB = "dir", SEL = null, LAYER = "MAIN_SCENE";
const openState = new Map();   // id -> acik/kapali

// ---------------------------------------------------------------- yardimci
async function api(path, body) {
  const r = await fetch(path, body ? { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) } : {});
  const j = await r.json().catch(() => ({}));
  if (!r.ok) throw Object.assign(new Error(j.error || r.statusText), {status:r.status});
  return j;
}
let toastT;
function toast(msg, err) {
  const t = $("#toast"); t.textContent = msg; t.className = "toast" + (err ? " err" : ""); t.hidden = false;
  clearTimeout(toastT); toastT = setTimeout(() => (t.hidden = true), err ? 4000 : 1800);
}
async function copy(text, what) {
  try { await navigator.clipboard.writeText(text); toast((what || "Kopyalandı") + ": " + (text.length > 70 ? text.slice(0, 70) + "…" : text)); }
  catch { toast("Panoya yazılamadı", true); }
}
const esc = (s) => String(s).replace(/[&<>]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;" }[c]));
function hl(text, q) {
  if (!q) return esc(text);
  const i = text.toLowerCase().indexOf(q); if (i < 0) return esc(text);
  return esc(text.slice(0, i)) + "<mark>" + esc(text.slice(i, i + q.length)) + "</mark>" + esc(text.slice(i + q.length));
}

// ---------------------------------------------------------------- durum
async function refreshStatus() {
  try {
    const s = await api("/api/status");
    // viztools acikken kodu guncellendiyse bu pencere eski kodla calisir: belirgin uyari
    let eskiUyari = document.getElementById("eskiUyari");
    if (s.eski && !eskiUyari) {
      eskiUyari = document.createElement("div"); eskiUyari.id = "eskiUyari";
      eskiUyari.style.cssText = "position:fixed;top:0;left:0;right:0;z-index:9999;background:#b00020;color:#fff;padding:10px 16px;font-weight:600;text-align:center";
      eskiUyari.textContent = "viztools güncellendi ama bu pencere eski kodla çalışıyor. Siyah viztools penceresini kapatıp viztools.bat'ı yeniden açın, sonra bu sayfayı yenileyin.";
      document.body.appendChild(eskiUyari);
    }
    $("#engineDot").className = "dot" + (s.engine ? " on" : "");
    $("#engineHint").textContent = s.engine ? "Engine bağlı" : "Engine kapalı";
    $("#engineSahne").textContent = !s.engine ? "Engine kapalı. Viz Artist'i açın ya da yandaki yollardan birini kullanın."
      : s.layers.MAIN_SCENE ? "Şu an açık: " + s.layers.MAIN_SCENE : "Engine bağlı ama açık sahne yok. Artist'te sahneyi açın.";
    $("#btnScan").disabled = !s.engine || s.scanning;
    if (s.offline) {
      $("#engineHint").textContent = "Çevrimdışı";
      $("#engineSahne").textContent = "Prova modunda Engine kapalı. Bir .via dosyası veya kayıtlı tarama seçin.";
    }
    $("#pYerel").hidden = !s.yerel;
    if (s.yerel) {
      $("#engineHint").textContent = $("#pYerel").dataset.acik === "true" ? "Yerel gönderim açık" : "Simülasyon";
      $("#engineSahne").textContent = "Bir .via dosyası seçin. Yerel Engine kontrolü Prova sekmesinde.";
    }
    if (s.scanning) {
      $("#progress").hidden = false;
      const [i, n] = s.progress; $("#bar").style.width = n ? (100 * i / n) + "%" : "15%";
      $("#progText").textContent = n ? `detay okunuyor ${i}/${n}` : "taranıyor…";
      setTimeout(refreshStatus, 400);
    } else {
      $("#progress").hidden = true;
      if (s.error) { toast("Tarama başarısız: " + s.error, true); }
    }
    // via dosyalari
    const sel = $("#viaFile"); const cur = sel.value;
    sel.innerHTML = '<option value="">— bulunan .via dosyaları —</option>' + s.via_files.map(f => `<option value="${esc(f.path)}">${esc(f.name)}  (${(f.size / 1048576).toFixed(1)} MB)</option>`).join("");
    if (cur) sel.value = cur;
    const rec = $("#recent"); rec.innerHTML = "";
    if (s.recent.length) {
      rec.appendChild(el("div", "label", "Son açılanlar"));
      s.recent.forEach(r => {
        const d = el("div", "item", (r.path.split(/[\\/]/).pop()) + (r.scene ? "  ›  " + r.scene : ""));
        d.title = r.path; d.onclick = () => loadVia(r.path, r.scene); rec.appendChild(d);
      });
    }
    if (JSON.stringify(taramalar)!==JSON.stringify(s.taramalar||[])) {
      taramalar=s.taramalar||[]; taramaCiz();
    }
    if (s.loaded && (!MODEL || MODEL.scene.scanned_at !== s.loaded.scanned_at)) await loadModel();
  } catch (e) { $("#engineHint").textContent = "viztools kapalı"; $("#engineSahne").textContent = "viztools penceresi kapanmış. viztools.bat'ı yeniden açın."; }
}

async function loadModel() {
  const r = await api("/api/model");
  if (!r.model) return;
  MODEL = r.model; SEL = null; openState.clear(); $("#search").value = "";
  const s = MODEL.scene;
  if (!projeGecerli()) {
    UYG.proje=null; UYG.mod="yeni"; UYG.hedefElle=false;
    $("#uAd").value=""; $("#uHedef").value=""; $("#uSahne").value="";
  }
  if (!UYG.izle) $("#uSonuc").hidden=true;
  $("#sceneName").textContent = s.name;
  $("#sceneMeta").textContent = `${s.source || "canlı engine"} · ${s.layer} · ${s.scanned_at.replace("T", " ")}`;
  const closed = MODEL.directors.filter(d => d.open === false);
  const chips = $("#chips"); chips.innerHTML = "";
  chips.appendChild(el("span", "chip", `${s.container_count} container`));
  chips.appendChild(el("span", "chip", `${s.director_count} director`));
  const fromVia = (s.source || "").toUpperCase().startsWith("VIA");
  chips.appendChild(fromVia ? el("span", "chip", ".via dosyasından")
    : el("span", "chip " + (closed.length ? "warn" : "ok"), closed.length ? `${closed.length} director kapalı` : "tümü okundu"));
  const w = $("#warn"); w.innerHTML = "";
  if (MODEL.warnings.length) {
    w.hidden = false; w.appendChild(el("span", null, MODEL.warnings[0]));
    if (closed.length) { const b = el("button", "btn", "Kapalı listesini kopyala"); b.onclick = () => copy(closed.map(d => d.name_path).join("\n"), "Kapalı director listesi"); w.appendChild(b); }
  } else w.hidden = true;
  $("#actions").hidden = false;
  $("#yuklu").hidden = false;
  $("#adimSahne").textContent = s.name;
  document.querySelectorAll(".adim, #btnAgac").forEach(b => { b.disabled = false; if (b.dataset.sayfa !== "agac") b.title = ""; });
  document.querySelector('.adim[data-sayfa="sahne"]').classList.add("bitti");
  $("#cntDir").textContent = MODEL.directors.length; $("#cntCon").textContent = MODEL.containers.length;
  denetimYukle();
  renderTree(); renderDetail(null);
  UYG.sahneDamga = null; if (!$("#uyg").hidden) uygYukle();
  if (!$("#prova").hidden) provaAc();
}

// ---------------------------------------------------------------- agac
function dirTree() {
  const byPath = new Map(); const roots = [];
  MODEL.directors.forEach(d => { d._kids = []; byPath.set(d.name_path, d); });
  MODEL.directors.forEach(d => {
    const pp = d.name_path.includes("$", 1) ? d.name_path.slice(0, d.name_path.lastIndexOf("$")) : "";
    const p = byPath.get(pp); (p ? p._kids : roots).push(d);
  });
  return roots;
}
function renderTree() {
  const q = $("#search").value.trim().toLowerCase();
  const box = $("#tree"); box.innerHTML = "";
  if (!MODEL) { box.appendChild(el("div", "empty", "Önce bir sahne yükleyin.")); return; }
  const nodes = TAB === "dir" ? dirTree() : MODEL.tree;
  const kids = (n) => TAB === "dir" ? n._kids : n.children;
  const matches = (n) => !q || (n.name + " " + n.name_path + " " + (n.text || "")).toLowerCase().includes(q);
  const sub = (n) => kids(n).some(k => matches(k) || sub(k));
  let shown = 0;
  const build = (list, parent, depth) => {
    list.forEach(n => {
      const self = matches(n), deep = sub(n);
      if (q && !self && !deep) return;
      shown++;
      const id = n.name_path; const wrap = el("div", "node");
      const row = el("div", "node-row" + (SEL && SEL.name_path === id && SEL._kind === TAB ? " sel" : "") + (n.active === false ? " off" : ""));
      const has = kids(n).length > 0;
      const tw = el("span", "twisty" + (has ? "" : " leaf"));
      const isOpen = openState.has(id) ? openState.get(id) : (q ? true : (TAB === "dir" ? true : depth < 1));
      tw.textContent = isOpen ? "▼" : "▶";
      tw.onclick = (e) => { e.stopPropagation(); openState.set(id, !isOpen); renderTree(); };
      row.appendChild(tw);
      const nm = el("span", "nm"); nm.innerHTML = hl(n.name, q); row.appendChild(nm);
      if (TAB === "con") {
        const info = n.text ? `"${n.text}"` : (n.plugins && n.plugins.length ? n.plugins.slice(0, 2).join(", ") : "");
        if (info) { const s = el("span", "sub"); s.innerHTML = hl(info, q); row.appendChild(s); }
        if (n.active === false) row.appendChild(el("span", "badge off", "pasif"));
      } else {
        if (n.open === false) row.appendChild(el("span", "badge closed", "kapalı"));
        else if (n.animated && n.animated.length) row.appendChild(el("span", "badge", n.animated.length + " kanal"));
      }
      row.onclick = () => { SEL = Object.assign({ _kind: TAB }, n); renderTree(); renderDetail(n); };
      row.ondblclick = () => copy(n.name_path, "Yol");
      wrap.appendChild(row);
      if (has) { const ch = el("div", "children" + (isOpen ? "" : " hid")); build(kids(n), ch, depth + 1); wrap.appendChild(ch); }
      parent.appendChild(wrap);
    });
  };
  build(nodes, box, 0);
  if (!shown) box.appendChild(el("div", "empty", "Eşleşen kayıt yok."));
}
function setAll(open) { if (!MODEL) return; const nodes = TAB === "dir" ? MODEL.directors : MODEL.containers; nodes.forEach(n => openState.set(n.name_path, open)); renderTree(); }

// ---------------------------------------------------------------- detay
function cmdRows(kind, n) {
  const L = LAYER, p = n.name_path;
  if (kind === "dir") return [
    ["Yol", p], ["Start", `${L}*STAGE*DIRECTOR*${p} START`], ["Continue", `${L}*STAGE*DIRECTOR*${p} CONTINUE`],
    ["Stop", `${L}*STAGE*DIRECTOR*${p} STOP`], ["Başa sar", `${L}*STAGE*DIRECTOR*${p}*GOTO_TRIO 0`],
    ["VizScript", `Stage.FindDirector("${p.replace(/^\$/, "").replace(/\$/g, "/")}").StartAnimation()`]];
  return [
    ["Yol", p], ["Text", `${L}*TREE*${p}*GEOM*TEXT SET metin`], ["Aktif", `${L}*TREE*${p}*ACTIVE SET 1`],
    ["Pozisyon", `${L}*TREE*${p}*TRANSFORMATION*POSITION SET 0 0 0`], ["Resim", `${L}*TREE*${p}*IMAGE SET IMAGE*/yol/resim`],
    ["VizScript", `Scene.FindContainer("${n.name}").Geometry.Text = "metin"`]];
}
function renderDetail(n) {
  const d = $("#detail"); d.innerHTML = "";
  if (!n) { d.innerHTML = '<div class="empty">Soldan bir director ya da container seçin.<br><span class="muted">Satıra tıkla: detay · çift tık: yolu kopyala</span></div>'; return; }
  const kind = TAB;
  d.appendChild(el("div", "kind", kind === "dir" ? "Director" : "Container"));
  d.appendChild(el("h2", null, n.name));
  const pills = el("div", "pills");
  if (kind === "dir") {
    if (n.open === false) d.appendChild(el("div", "desc", "Artist'te kapalı: içeriği okunamadı. Stage'de dalı açıp kaydedin, tekrar tarayın."));
    if (n.sub_directors && n.sub_directors.length) n.sub_directors.forEach(s => pills.appendChild(el("span", "pill", "↳ " + s)));
    (n.animated || []).forEach(a => pills.appendChild(el("span", "pill", a.container ? `${a.container} · ${a.channels.join("/") || "kapalı"}` : a.channels.join("/"))));
    if (!pills.childElementCount && n.open !== false) d.appendChild(el("div", "desc", "Oynattığı container bilgisi yok (.via'dan okunmuş olabilir)."));
  } else {
    pills.appendChild(el("span", "pill", "#" + n.id));
    if (n.active != null) pills.appendChild(el("span", "pill", n.active ? "aktif" : "pasif"));
    (n.plugins || []).forEach(p => pills.appendChild(el("span", "pill", p)));
    if (n.children && n.children.length) pills.appendChild(el("span", "pill", n.children.length + " alt container"));
    if (n.text) d.appendChild(el("div", "desc", `“${n.text}”`));
  }
  if (pills.childElementCount) d.appendChild(pills);
  d.appendChild(el("div", "sect", "Tıkla → kopyala"));
  cmdRows(kind, n).forEach(([lab, val]) => {
    const c = el("div", "cmd"); c.appendChild(el("span", "lab", lab)); c.appendChild(el("span", "val", val)); c.appendChild(el("span", "cp", "kopyala"));
    c.onclick = () => copy(val, lab); d.appendChild(c);
  });
  $("#cmd").value = kind === "dir" ? `${LAYER}*STAGE*DIRECTOR*${n.name_path}*NAME GET` : `${LAYER}*TREE*${n.name_path}*GEOM*TEXT GET`;
}

// ---------------------------------------------------------------- via
async function loadVia(path, scene) {
  if (!path) { toast("Bir .via dosyası seçin ya da yolunu yazın", true); return; }
  try {
    const r = await api("/api/via/load", { path, scene });
    if (r.choose) { const s = await chooseScene(r.choose, path); if (s) return loadVia(path, s); return; }
    UYG.proje=null;
    toast("Yüklendi: " + r.scene.name); await loadModel(); $("#sayfaSahne").scrollTop=0; refreshStatus();
  } catch (e) { toast(e.message, true); }
}
function chooseScene(scenes, path) {
  return new Promise(res => {
    const m = $("#modal"), list = $("#modalList"), f = $("#modalFilter");
    $("#modalTitle").textContent = `${path.split(/[\\/]/).pop()} · ${scenes.length} sahne`;
    const fill = () => { const q = f.value.toLowerCase(); list.innerHTML = ""; scenes.filter(s => s.toLowerCase().includes(q)).forEach(s => { const d = el("div", null, s); d.onclick = () => { m.hidden = true; res(s); }; list.appendChild(d); }); };
    f.value = ""; f.oninput = fill; fill(); m.hidden = false; f.focus();
    f.onkeydown = (e) => { if (e.key === "Enter" && list.firstChild) list.firstChild.click(); if (e.key === "Escape") { m.hidden = true; res(null); } };
    $("#modalClose").onclick = () => { m.hidden = true; res(null); };
  });
}

// ---------------------------------------------------------------- sahne denetimi (tasarimci icin)
const DEN_SONUC = {
  hazir: ["ok", "Hazır", "Araç bu sahneyi tahmin yürütmeden tanıyor."],
  tahminli: ["uyari", "Çalışır, ama tahmin var", "Uygulama üretilir. Uyarılar sahnede düzeltilirse reji soru yanıtlamak zorunda kalmaz."],
  eksik: ["hata", "Eksik", "Hatalar düzeltilmeden uygulama eksik ya da yanlış çıkar."],
};
const DEN_DUZEY = { hata: "Hatalar", uyari: "Uyarılar", bilgi: "Bilgi" };

async function denetimYukle() {
  const kutu = $("#den");
  if (!MODEL) { kutu.innerHTML = '<div class="empty">Önce bir sahne yükleyin.</div>'; return; }
  let d;
  try { d = await api("/api/denetim"); } catch (e) { kutu.innerHTML = ""; kutu.appendChild(el("div", "empty", e.message)); return; }
  const sorun = d.sayim.hata + d.sayim.uyari;
  const say = $("#cntDen"); say.hidden = false; say.textContent = sorun || "✓"; say.className = "count " + (d.sayim.hata ? "kotu" : sorun ? "orta" : "iyi");
  say.title = sorun ? `${d.sayim.hata} hata, ${d.sayim.uyari} uyarı` : "Sorun bulunamadı";
  kutu.innerHTML = "";
  const [sinif, baslik, acik] = DEN_SONUC[d.sonuc];
  const ust = el("div", "den-ust " + sinif);
  const yazi = el("div"); yazi.appendChild(el("b", null, baslik)); yazi.appendChild(el("div", "small", acik)); ust.appendChild(yazi);
  ust.appendChild(el("span", "den-say", `${d.sayim.hata} hata · ${d.sayim.uyari} uyarı · ${d.sayim.bilgi} bilgi`));
  const b1 = el("button", "btn", "Kuralları aç"); b1.onclick = () => api("/api/open?what=kurallar").catch(e => toast(e.message, true)); ust.appendChild(b1);
  const b2 = el("button", "btn", "Raporu aç"); b2.onclick = () => api("/api/open?what=denetim").catch(e => toast(e.message, true)); ust.appendChild(b2);
  const b3 = el("button", "btn primary", d.sonuc === "eksik" ? "Yine de uygulamaya geç" : "Devam: uygulama"); b3.onclick = () => sayfaSec("uyg"); ust.appendChild(b3);
  kutu.appendChild(ust);

  const t = d.taninan, tan = el("div", "den-tan");
  tan.appendChild(el("div", "den-h", "Aracın bu sahnede tanıdıkları"));
  const satir = (ad, liste) => { const s = el("div", "den-satir"); s.appendChild(el("span", "den-ad", ad));
    const c = el("div", "den-chips"); (liste.length ? liste : ["yok"]).forEach(x => c.appendChild(el("span", "chip" + (liste.length ? "" : " bos"), x))); s.appendChild(c); tan.appendChild(s); };
  satir("Bantlar", t.bantlar.map(b => b.tek === b.cift ? `${b.etiket}  (${b.tek})` : `${b.etiket}  (${b.tek} / ${b.cift})`));
  satir("Kulakçıklar", t.kulakciklar);
  satir("Yazılı grafikler", t.ozeller);
  satir("Yazısız grafikler", t.ogeler);
  if (t.ayri_buton_olmayan.length) satir("Ayrı butonu olmayanlar", t.ayri_buton_olmayan);
  kutu.appendChild(tan);

  if (!d.bulgular.length) kutu.appendChild(el("div", "muted", "Düzeltilecek bir şey bulunamadı."));
  Object.keys(DEN_DUZEY).forEach(duzey => {
    const liste = d.bulgular.filter(b => b.duzey === duzey);
    if (!liste.length) return;
    kutu.appendChild(el("div", "den-h", `${DEN_DUZEY[duzey]} (${liste.length})`));
    liste.forEach(b => {
      const k = el("div", "den-b " + duzey);
      k.appendChild(el("b", null, b.konu));
      k.appendChild(el("div", null, b.mesaj));
      if (b.cozum) { const c = el("div", "den-c"); c.appendChild(el("span", null, "Çözüm: ")); c.appendChild(document.createTextNode(b.cozum)); k.appendChild(c); }
      kutu.appendChild(k);
    });
  });
}

// ---------------------------------------------------------------- program klasorunden uygulama (arsiv)
const PROJE = { via: "", ozet: null, secili: new Set(), sonuc: null, programlar: [] };
const pKimlik = (klasor, ad) => klasor + "\u0001" + ad;

let taramalar=[], kaynakNo=0;
const araMetin = s=>s.toLocaleLowerCase("tr").replaceAll("ı","i").replaceAll("_"," ");
function taramaCiz() {
  const kutu=$("#taramalar"), ara=araMetin($("#taramaAra").value.trim());
  kutu.replaceChildren();
  for (const t of taramalar.filter(t=>araMetin(t.name).includes(ara))) {
    const b=el("button","tarama-satir");
    b.append(el("b",null,t.name),el("span","muted small",new Date(t.zaman*1000).toLocaleDateString("tr-TR")),el("span",null,"→"));
    b.onclick=async()=>{
      try {
        await api("/api/tarama/load",{path:t.path});
        UYG.proje=null; await loadModel();
        $("#sayfaSahne").scrollTop=0;
      } catch(e) { toast(e.message,true); }
    };
    kutu.appendChild(b);
  }
  if (!kutu.childElementCount) kutu.appendChild(el("p","muted",ara?"Bu adla bir sahne bulunamadı.":"Henüz tarama yok."));
}
$("#taramaAra").oninput=taramaCiz;

function kaynakSec(ad) {
  kaynakNo++;
  document.querySelectorAll("[data-kaynak]").forEach(b=>{
    const aktif=b.dataset.kaynak===ad;
    b.setAttribute("aria-pressed",String(aktif));
    $("#"+b.dataset.kaynak).hidden=!aktif;
  });
  $("#proje").hidden=true;
  if (ad==="tarama") $("#taramaAra").focus();
  if (ad==="kayit") kayitlariYukle();
}
document.querySelectorAll("[data-kaynak]").forEach(b=>b.onclick=()=>kaynakSec(b.dataset.kaynak));
$("#yeniArsiv").onclick=()=>kaynakSec("arsiv");
$("#kaynakGeri").onclick=()=>{ $("#proje").hidden=true; $("#sayfaSahne").scrollTop=0; };
$("#arsivGeri").onclick=()=>{ $("#proje").classList.remove("sonuc-acik"); $("#projeSonuc").hidden=true; };

async function kayitlariYukle() {
  const liste=$("#kayitListesi");
  try {
    const {projeler}=await api("/api/proje/kayitlar");
    liste.replaceChildren();
    if (!projeler.length) liste.appendChild(el("p","muted","İlk projen için bir .via arşivi aç ve program klasörünü oku."));
    for (const p of projeler) {
      const b=el("button","kayit-satir"), bilgi=el("span","kayit-bilgi");
      b.type="button";
      const ad=p.grup.replace(/\/REJI$/i,"").replaceAll("_"," ");
      const simge=el("span","kayit-simge");
      simge.innerHTML='<svg viewBox="0 0 80 54" fill="none" stroke="currentColor" stroke-width="1.7"><rect x="12" y="9" width="56" height="36" rx="3"/><path d="M17 33h31m-31 5h44M40 9v19M12 28h56"/><path stroke-width="3" d="M18 18h6m3 0h5"/><circle cx="61" cy="16" r="2" fill="currentColor"/></svg>';
      bilgi.append(el("b",null,ad),el("small",null,p.adet+" sahne  ·  "+new Date(p.zaman*1000).toLocaleDateString("tr-TR")));
      const git=el("span","kayit-git","Projeyi aç  →");
      b.append(simge,bilgi,git); b.title=p.grup;
      b.onclick=async()=>{
        const no=++kaynakNo;
        b.disabled=true; git.textContent="Okunuyor…";
        try {
          const sonuc=await api("/api/proje/kayit",{grup:p.grup});
          if (no!==kaynakNo) return;
          PROJE.via=""; PROJE.baslik=ad;
          projeSonuclari(sonuc.sahneler,true);
        } catch(e) { toast(e.message,true); }
        finally { b.disabled=false; git.textContent="Projeyi aç  →"; }
      };
      liste.appendChild(b);
    }
  } catch(e) { liste.textContent="Projeler okunamadı. Uygulama oluşturucuyu yeniden açın."; }
}

function projeSonuclari(sahneler,kayitli) {
  PROJE.sonuc=sahneler;
  PROJE.programlar=[];
  const adaylar=projeAdaylari(), oneriler=programOnerileri(adaylar);
  PROJE.programlar=kayitli ? oneriler : oneriler.slice(0,1);
  if (!PROJE.programlar.length && adaylar.length) PROJE.programlar.push(yeniProgram(adaylar[0]));
  if (kayitli) {
    for (const p of PROJE.programlar) for (const s of sahneler.filter(eksikBant)) p.haric.add(s.yol);
  }
  $("#proje").hidden=false;
  $("#proje").classList.toggle("kayitli",kayitli);
  $("#proje").classList.add("sonuc-acik");
  projeSonucCiz();
  $("#sayfaSahne").scrollTop=0;
}

async function projeAc() {
  const via = $("#viaPath").value.trim() || $("#viaFile").value;
  if (!via) { toast("Önce bir .via dosyası seçin ya da yolunu yazın", true); return; }
  const b = $("#btnProje"); b.disabled = true; b.textContent = "Arşiv okunuyor…";
  try {
    PROJE.ozet = await api("/api/proje/arsiv", { path: via });
    PROJE.via = via; PROJE.secili = new Set(); PROJE.sonuc = null; PROJE.programlar = [];
    const sel = $("#projeKok");
    sel.innerHTML = PROJE.ozet.kokler.map(k => `<option>${esc(k)}</option>`).join("");
    if (!PROJE.ozet.kokler.length) { toast("Arşivde sahne klasörü bulunamadı", true); return; }
    $("#proje").classList.remove("kayitli","sonuc-acik"); $("#projeAra").value="";
    $("#proje").hidden = false; $("#projeSonuc").hidden = true;
    projeCiz();
    $("#proje").scrollIntoView({ behavior: "smooth", block: "start" });
  } catch (e) { toast(e.message, true); }
  finally { b.disabled = false; b.textContent = "Program klasörünü aç"; }
}

function projeCiz() {
  const kok = $("#projeKok").value, kutu = $("#projeKlasorler"); kutu.innerHTML = "";
  const klasorler = Object.entries(PROJE.ozet.klasorler).filter(([y]) => y === kok || y.startsWith(kok + "/"));
  const ara=araMetin($("#projeAra").value.trim());
  PROJE.gorunen=[];
  klasorler.forEach(([yol, sahneler]) => {
    sahneler=sahneler.filter(ad=>araMetin(yol+"/"+ad).includes(ara));
    if (!sahneler.length) return;
    PROJE.gorunen.push(...sahneler.map(ad=>pKimlik(yol,ad)));
    const blok = el("div", "proje-k");
    const bas = el("div", "proje-k-b");
    bas.appendChild(el("b", null, yol === kok ? "(klasörün kendisi)" : yol.slice(kok.length + 1).replace(/_/g, " ")));
    bas.appendChild(el("span", "muted small", sahneler.length + " sahne"));
    const hepsi = el("button", "proje-hepsi", "Tümünü seç / kaldır"); hepsi.type = "button";
    hepsi.onclick = () => {
      const tumu = sahneler.every(a => PROJE.secili.has(pKimlik(yol, a)));
      sahneler.forEach(a => tumu ? PROJE.secili.delete(pKimlik(yol, a)) : PROJE.secili.add(pKimlik(yol, a)));
      projeCiz();
    };
    bas.appendChild(hepsi); blok.appendChild(bas);
    const liste = el("div", "proje-s");
    sahneler.slice().sort((a, b) => a.localeCompare(b, "tr", { numeric: true })).forEach(ad => {
      const l = el("label", "proje-sahne"), c = el("input"); c.type = "checkbox"; c.checked = PROJE.secili.has(pKimlik(yol, ad));
      c.onchange = () => { c.checked ? PROJE.secili.add(pKimlik(yol, ad)) : PROJE.secili.delete(pKimlik(yol, ad)); projeSay(); };
      l.appendChild(c); l.appendChild(el("span", null, ad)); liste.appendChild(l);
    });
    blok.appendChild(liste); kutu.appendChild(blok);
  });
  if (!PROJE.gorunen.length) kutu.appendChild(el("span","muted","Eşleşen sahne yok."));
  projeSay();
}
$("#projeAra").oninput=projeCiz;
$("#projeTum").onclick=()=>{ PROJE.gorunen.forEach(k=>PROJE.secili.add(k)); projeCiz(); };
$("#projeTemizle").onclick=()=>{ PROJE.secili.clear(); projeCiz(); };
function projeSay() {
  $("#projeSayi").textContent = PROJE.secili.size ? PROJE.secili.size + " sahne seçildi" : "Henüz sahne seçilmedi";
  $("#btnProjeOku").disabled = !PROJE.secili.size;
}

async function projeOku() {
  const sahneler = [...PROJE.secili].map(k => { const [klasor, ad] = k.split("\u0001"); return { klasor, ad }; });
  const b = $("#btnProjeOku"); b.disabled = true; b.textContent = sahneler.length + " sahne okunuyor…";
  try {
    const sonuc=await api("/api/proje/oku",{path:PROJE.via,sahneler});
    PROJE.baslik=$("#projeKok").value.replace(/\/REJI$/i,"").split("/").pop().replaceAll("_"," ");
    projeSonuclari(sonuc.sahneler,false);
  } catch (e) { toast(e.message, true); }
  finally { b.textContent = "Seçilen sahneleri oku"; projeSay(); }
}

function projeAdaylari() {
  const puan = s => (s.tur === "kj" ? 2 : 0) + (/(^|\/)KJ$/i.test(s.klasor) ? 1 : 0);
  return PROJE.sonuc.filter(s => s.tur === "kj" || s.kj_aday)
    .sort((a,b) => puan(b)-puan(a) || b.ad.localeCompare(a.ad, "tr", {numeric:true}));
}

function yeniProgram(kj) {
  return { ad: kj.ad, kj, haric: new Set() };
}

// Aynı klasördeki numaralı KJ sürümlerinden en yenisini öner. Var olan seçimlere dokunma.
function programOnerileri(adaylar) {
  const klasorler=new Set(PROJE.programlar.map(p=>p.kj.klasor)), sonuc=[];
  const surum=s=>Number(s.ad.match(/[_-]V(\d+)$/i)?.[1] || 0);
  const klasorSirasi=[...new Set(adaylar.map(s=>s.klasor))];
  const sirala=(a,b)=>klasorSirasi.indexOf(a.klasor)-klasorSirasi.indexOf(b.klasor) || surum(b)-surum(a);
  for (const s of adaylar.filter(x=>x.tur==="kj").sort(sirala)) {
    if (klasorler.has(s.klasor)) continue;
    klasorler.add(s.klasor);
    const p=yeniProgram(s);
    const yerel=adaylar.filter(k=>k.tur==="kj" && !/(^|\/)KJ$/i.test(k.klasor) &&
      !s.yol.startsWith(k.klasor+"/"));
    for (const x of PROJE.sonuc) {
      if (yerel.some(k=>x.yol.startsWith(k.klasor+"/"))) p.haric.add(x.yol);
    }
    sonuc.push(p);
  }
  return sonuc;
}

function programPlani(p) {
  const sec = tur => PROJE.sonuc.filter(s => s.tur === tur && s !== p.kj && !p.haric.has(s.yol)).map(s => s.kalem);
  return { ad:p.ad.trim(), sahne:p.kj.yol, tarama:p.kj.tarama, grafikler:sec("grafik"), kelebekler:sec("kelebek") };
}

function programSatiri(p, i, adaylar, kutu) {
  const blok = el("div","pr-satir"), bas = el("div","pr-bas");
  const dugme = (metin, islem) => {
    const b = el("button","btn",metin); b.type="button";
    b.onclick=()=>{islem(); projeSonucCiz();};
    bas.appendChild(b);
  };
  const ad = el("input","input"); ad.value=p.ad; ad.maxLength=100; ad.placeholder="Program adı";
  ad.setAttribute("aria-label","Program adı " + (i+1));
  ad.oninput=()=>{p.ad=ad.value;};
  const sec = el("select","select"); sec.setAttribute("aria-label","KJ sahnesi " + (i+1));
  adaylar.forEach((s,j)=>{
    const o=el("option",null,s.ad+"  ·  "+s.klasor); o.value=j; o.selected=p.kj===s; sec.appendChild(o);
  });
  sec.onchange=()=>{
    const s=adaylar[Number(sec.value)];
    if (p.ad===p.kj.ad) p.ad=s.ad;
    p.kj=s; projeSonucCiz();
  };
  bas.append(ad,sec);
  if (i===0) bas.appendChild(el("b","pr-ilk","Açılış programı"));
  else dugme("Açılış yap",()=>{ PROJE.programlar.splice(i,1); PROJE.programlar.unshift(p); });
  if (PROJE.programlar.length>1) dugme("Kaldır",()=>PROJE.programlar.splice(i,1));
  blok.appendChild(bas);
  const detay = el("details"), ozet = el("summary");
  const say = ()=>{
    const plan=programPlani(p);
    ozet.textContent=(p.kj.kj_ozet || p.kj.ozet)+"   ·   "+plan.grafikler.length+" grafik, "+plan.kelebekler.length+" kelebek   ·   Sahneleri seç";
  };
  say(); detay.appendChild(ozet);
  for (const tur of ["grafik","kelebek"]) {
    const liste=PROJE.sonuc.filter(s=>s.tur===tur && s!==p.kj);
    if (!liste.length) continue;
    const baslik=el("div","proje-k-b"), alan=el("div","proje-s");
    baslik.appendChild(el("b",null,tur==="grafik"?"Grafikler":"Kelebekler"));
    const tumu=el("button","proje-hepsi","Tümünü seç / kaldır"); tumu.type="button";
    tumu.onclick=()=>{
      const aktif=liste.some(s=>p.haric.has(s.yol));
      alan.querySelectorAll("input").forEach(c=>{ c.checked=aktif; c.onchange(); });
    };
    baslik.appendChild(tumu);
    liste.forEach(s=>{
      const l=el("label","proje-sahne"), c=el("input"); c.type="checkbox"; c.checked=!p.haric.has(s.yol);
      c.onchange=()=>{ if (c.checked) p.haric.delete(s.yol); else p.haric.add(s.yol); say(); };
      l.title=s.yol; l.append(c,el("span",null,(tur==="grafik"?s.sekme+" / ":"")+s.ad)); alan.appendChild(l);
    });
    detay.append(baslik,alan);
  }
  blok.appendChild(detay); kutu.appendChild(blok);
}

function eksikBant(s) {
  return s.tur==="grafik" && !s.kj_aday && /(^|[_\-\s])KJ([_\-\s\d]|$)/i.test(s.ad);
}
function projeSonucCiz() {
  const kutu = $("#projeSonuc"); kutu.innerHTML = ""; kutu.hidden = false;
  const S=PROJE.sonuc, kjler=projeAdaylari(), kel=S.filter(s=>s.tur==="kelebek"),
    hata=S.filter(s=>s.tur==="hata"), gr=S.filter(s=>s.tur==="grafik" && s!==PROJE.programlar[0]?.kj);
  kutu.appendChild(el("h2", null, (PROJE.baslik||"Uygulama")+" · Program seçimi"));
  const bolum = (baslik, aciklama) => { const d = el("div", "proje-k"); const b = el("div", "proje-k-b"); b.appendChild(el("b", null, baslik)); b.appendChild(el("span", "muted small", aciklama)); d.appendChild(b); (kutu.querySelector(".sahne-detay") || kutu).appendChild(d); return d; };

  const dk = bolum("Reji programları", !kjler.length ? "KJ bandı tanınmadı. Bir alt bant sahnesi daha seçin."
    : "Solda program adını, sağda KJ sahnesini seç. Tasarım ekranında açılış programını düzenleyebilirsin.");
  PROJE.programlar.forEach((p,i)=>programSatiri(p,i,kjler,dk));
  if (kjler.length) {
    const ekle=el("button","btn","＋ Program ekle"); ekle.type="button";
    ekle.onclick=()=>{
      const p=oneriler[0] || yeniProgram(kjler.find(s=>!PROJE.programlar.some(x=>x.kj===s)) || kjler[0]);
      if (PROJE.programlar.some(x=>x.ad===p.ad)) p.ad="Program "+(PROJE.programlar.length+1);
      PROJE.programlar.push(p); projeSonucCiz();
    };
    const islemler=el("div","pr-bas");
    islemler.appendChild(ekle);
    const oneriler=programOnerileri(kjler);
    if (oneriler.length) {
      const tumu=el("button","btn","Diğer KJ klasörlerini ekle (+"+oneriler.length+")");
      tumu.title=oneriler.map(p=>p.ad).join(", ");
      tumu.type="button";
      tumu.onclick=()=>{ PROJE.programlar.push(...oneriler); projeSonucCiz(); };
      islemler.appendChild(tumu);
    }
    dk.appendChild(islemler);
  }
  const eksik=gr.filter(eksikBant);
  if (eksik.length) dk.appendChild(el("div","oz-uyari","KJ bandı tanınmadı. Bu sahneler yalnızca grafik olarak listelendi — "+eksik.map(s=>s.ad).join(", ")));
  const alt=el("div","proje-alt");
  alt.appendChild(el("span","muted",PROJE.programlar.length+" program · Tek Windows uygulaması"));
  for (const [sayfa,ad] of [["den","Sahneyi denetle"],["uyg","Tasarıma geç  →"]]) {
    const git=el("button",sayfa==="uyg"?"btn primary big":"btn",ad);
    git.disabled=!PROJE.programlar.length; git.onclick=()=>projeUygula(sayfa); alt.appendChild(git);
  }
  kutu.appendChild(alt);
  const detaylar=el("details","sahne-detay");
  detaylar.appendChild(el("summary",null,"Okunan sahneleri incele ("+S.length+")"+(hata.length?" · "+hata.length+" hata":"")));
  kutu.appendChild(detaylar);
  if (kel.length) {
    const d = bolum("KELEBEK sekmesi", kel.length + " kelebek sahnesi");
    const c = el("div", "proje-kel");
    kel.forEach(s => { const k = el("div", "proje-kel-k");
      if (s.resim) { const i = el("img"); i.src = "/api/proje/resim?yol=" + encodeURIComponent(s.resim); i.alt = ""; i.loading = "lazy"; k.appendChild(i); }
      k.appendChild(el("b", null, s.kalem.etiket)); k.appendChild(el("span", "muted small", s.ozet)); c.appendChild(k); });
    d.appendChild(c);
  }
  [...new Set(gr.map(s => s.sekme))].forEach(sekme => {
    const d = bolum(sekme + " sekmesi", "GRAFİK penceresinde ayrı sekme");
    gr.filter(s => s.sekme === sekme).forEach(s => {
      const satir = el("div", "proje-gr"); satir.appendChild(el("b", null, s.ad)); satir.appendChild(el("span", "muted small", s.ozet));
      const c = el("div", "den-chips"); s.kalem.gruplar.slice(0, 14).forEach(g => c.appendChild(el("span", "chip", g.etiket + (g.alanlar.length ? "  ·  " + g.alanlar.length : ""))));
      if (s.kalem.gruplar.length > 14) c.appendChild(el("span", "chip bos", "+" + (s.kalem.gruplar.length - 14)));
      satir.appendChild(c); d.appendChild(satir);
    });
  });
  if (hata.length) {
    const d = bolum("Okunamayanlar", hata.length + " sahne");
    hata.forEach(s => d.appendChild(el("div", "small", s.ad + ": " + s.ozet)));
  }

}

async function projeUygula(sayfa) {
  const kj=PROJE.programlar[0]?.kj;
  if (!kj) return;
  const [ilk,...programlar]=PROJE.programlar.map(programPlani);
  const adlar=[ilk,...programlar].map(p=>p.ad.toLocaleLowerCase("tr").replaceAll("ı","i"));
  if (adlar.includes("") || new Set(adlar).size!==adlar.length) { toast("Her programa farklı bir ad verin",true); return; }
  try {
    const r=await api("/api/proje/kj", { path: PROJE.via, klasor: kj.klasor, ad: kj.ad, kimlik:kj.kimlik });
    UYG.proje = { ...ilk, kj:kj.ad, programlar, damga:r.scene.scanned_at, secim:PROJE.sonuc };
    UYG.sahneDamga=null; UYG.mod="yeni"; UYG.hedefElle=false;
    $("#uAd").value=(PROJE.baslik||ilk.ad)+" Reji";
    $("#uHedef").value=""; $("#uAd").oninput();
    await loadModel();
    toast("Proje yüklendi: " + kj.ad);
    sayfaSec(sayfa);
  } catch (e) { toast(e.message, true); }
}

// ---------------------------------------------------------------- olaylar
$("#btnScan").onclick = async () => { LAYER = $("#layer").value; try { await api("/api/scan", { layer: LAYER, details: $("#details").checked }); refreshStatus(); } catch (e) { toast(e.message, true); } };
$("#btnVia").onclick = () => loadVia($("#viaPath").value.trim() || $("#viaFile").value);
$("#viaFile").onchange = () => { if ($("#viaFile").value) $("#viaPath").value = ""; };
$("#btnProje").onclick = projeAc;
$("#projeKok").onchange = () => { PROJE.secili = new Set(); $("#projeSonuc").hidden = true; projeCiz(); };
$("#btnProjeOku").onclick = projeOku;
$("#layer").onchange = () => { LAYER = $("#layer").value; if (SEL) renderDetail(SEL); };
document.querySelectorAll(".tab").forEach(t => t.onclick = () => {
  document.querySelectorAll(".tab").forEach(x => x.classList.remove("active")); t.classList.add("active");
  TAB = t.dataset.tab; SEL = null; renderTree(); renderDetail(null);
});

/** Adimlar: sahne -> den(etim) -> uyg(ulama); agac: director / container agaci (gelismis). */
function sayfaSec(ad) {
  if (ad !== "prova" && !$("#prova").hidden && !provaAyril()) return;
  if (ad !== "sahne" && !MODEL) { toast("Önce bir sahne yükleyin", true); return; }
  [["sahne", "sayfaSahne"], ["den", "den"], ["uyg", "uyg"], ["prova", "prova"], ["agac", "sayfaAgac"]].forEach(([k, id]) => ($("#" + id).hidden = k !== ad));
  if (ad === "sahne") $("#proje").hidden=true;
  if (ad === "prova") provaAc();
  document.querySelectorAll("[data-sayfa]").forEach(b => b.classList.toggle("active", b.dataset.sayfa === ad));
  if (ad === "den") denetimYukle();
  if (ad === "uyg") uygYukle();
  if (ad === "agac") { renderTree(); renderDetail(SEL); }
}
document.querySelectorAll("[data-sayfa]").forEach(b => b.onclick = () => sayfaSec(b.dataset.sayfa));
document.querySelectorAll("[data-git]").forEach(b => b.onclick = () => sayfaSec(b.dataset.git));
$("#search").oninput = renderTree;
$("#btnExpand").onclick = () => setAll(true);
$("#btnCollapse").onclick = () => setAll(false);
document.querySelectorAll("[data-open]").forEach(b => b.onclick = () => api("/api/open?what=" + b.dataset.open).catch(e => toast(e.message, true)));
$("#btnVizScript").onclick = async () => { try { const r = await api("/api/vizscript"); copy(r.text, "VizScript iskeleti"); } catch (e) { toast(e.message, true); } };
$("#btnSend").onclick = async () => { try { const r = await api("/api/send", { command: $("#cmd").value }); $("#cmdOut").textContent = r.result; } catch (e) { $("#cmdOut").textContent = e.message; } };
$("#cmd").onkeydown = (e) => { if (e.key === "Enter") $("#btnSend").click(); };
document.addEventListener("keydown", (e) => {
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "f" && !$("#sayfaAgac").hidden) { e.preventDefault(); $("#search").focus(); $("#search").select(); }
  if (e.key === "Escape" && document.activeElement === $("#search")) { $("#search").value = ""; renderTree(); }
});

kayitlariYukle();
refreshStatus();
setInterval(() => { if (!$("#progress").hidden) return; refreshStatus(); }, 8000);
