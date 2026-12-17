// node tests/prova_web.js — DOM ve çevrimdışı API taklitleri ile prova etkileşimleri.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");
const oku = ad => fs.readFileSync(path.join(__dirname, "..", "web", ad), "utf8");
const html = oku("index.html");
const js = oku("prova.js");
const ids = [...html.matchAll(/\bid="([^"]+)"/g)].map(m => m[1]);
for (const [,id] of js.matchAll(/\$\("#(\w+)"\)/g)) assert.equal(ids.filter(x => x === id).length, 1, id);
function el(tag, cls, textContent) {
  return {tag, cls, textContent, children:[], dataset:{}, classList:{add(){}},
    append(...items){ this.children.push(...items); },
    appendChild(x){ this.append(x); },
    replaceChildren(){ this.children.length = 0; },
    querySelectorAll(tag){ return this.children.filter(c => c.tag === tag); },
    setAttribute(k,v){ this[k] = v; },
    get childElementCount(){ return this.children.length; }
  };
}
const dom = new Map(ids.map(id => ["#"+id, el("div")]));
const $ = k => dom.get(k);
const kartlar = [{id:"bant:", etiket:"Normal", giris:"$IN", cikis:"$OUT", alanlar:["Üst", "Alt"]}];
const api = async (p,{olaylar}) => {
  assert.equal(p, "/api/prova");
  const aktif = olaylar.at(-1)?.islem === "ver" ? [{...olaylar.at(-1), etiket:"Normal", yuva:0}] : [];
  return {sahne:"A",surum:"abc",aktif,kartlar,kanit:{},oneriler:[],tahminler:[],adimlar:olaylar.map(o=>[o.islem])};
};
const listeners = {};
const ctx = vm.createContext({document:{addEventListener(k, f){listeners[k] = f;}}, el, $, api, setTimeout, clearTimeout, MODEL:{scene:{name:"A"}}});
vm.runInContext(js,ctx);
const pixel = (...a) => new Uint8ClampedArray(a);
const fark = pixel(10,20,30,255, 0,0,0,10);
assert.equal(ctx.pikselFarki(fark,pixel(10,20,38,255, 0,0,0,19),8),1);
assert.deepEqual(Array.from(fark.slice(4)),[255,32,32,255]);
assert.throws(()=>ctx.pikselFarki(pixel(1),pixel(1),-1));
(async () => {
  await ctx.provaAc();
  assert.equal($("#pVer").textContent, "VER");
  const ust = $("#pAlan").children[0].children[0];
  ust.value = "Deneme"; ust.oninput();
  $("#pForm").onsubmit({preventDefault(){}});
  await new Promise(resolve=>setImmediate(resolve));
  assert.equal($("#pVer").textContent, "GÜNCELLE");
  assert.equal($("#pAktif").children[0].children[1].textContent, "Deneme");
  await $("#pAl").onclick();
  assert.equal($("#pAl").disabled, true);
  await $("#pGeri").onclick();
  assert.equal($("#pAl").disabled, false);
  await $("#pTemiz").onclick();
  assert.equal($("#pGeri").disabled, true);
  kartlar[0].guncelle = true;
  ctx.provaSec("bant:");
  assert.equal($("#pGuncelle").disabled,true);
  assert.equal($("#pVerGuncelle").hidden,false);
  $("#pForm").onsubmit({preventDefault(){},submitter:{id:"pVerGuncelle"}});
  await new Promise(resolve=>setImmediate(resolve));
  assert.equal(vm.runInContext("PR.olay.at(-1).islem",ctx),"ver_guncelle");
  await ctx.provaIslem({islem:"ver",id:"bant:",deger:["A",""]});
  assert.equal($("#pGuncelle").disabled,false);
  $("#pForm").onsubmit({preventDefault(){},submitter:{id:"pGuncelle"}});
  await new Promise(resolve=>setImmediate(resolve));
  assert.equal(vm.runInContext("PR.olay.at(-1).islem",ctx),"guncelle");
  await $("#pTemiz").onclick();
  let f7 = 0;
  $("#pF7").click = () => ++f7;
  listeners.keydown({key:"F7", preventDefault(){}});
  listeners.keydown({key:"F7", repeat:true, preventDefault(){}});
  $("#prova").hidden = true;
  listeners.keydown({key:"F7", preventDefault(){}});
  assert.equal(f7,1);
  assert.equal($("#pHata").textContent,"");
  $("#prova").hidden = false;
  const local = [];
  ctx.api = async (p, body) => {
    if (p === "/api/prova") return api(p,body);
    assert.equal(p, "/api/yerel");
    local.push(body);
    if (body.islem === "kontrol") return {anahtar:"key", ad:"A", dis:"", yayinda:false};
    if (body.islem === "kapat") return {};
    const r = await api("/api/prova", {olaylar:[body.olay]});
    return {...r, yerel:{olay:body.olay, adet:3}};
  };
  await ctx.provaIslem({id:"bant:", islem:"ver", deger:["Simülasyon", ""]});
  await $("#pKontrol").onclick();
  assert.equal($("#pEtkin").hidden,false);
  $("#pEtkin").onclick();
  assert.equal($("#pGeri").disabled,true);
  assert.equal($("#pAktif").children.length,0);
  assert.equal(local.length,1);
  await ctx.provaIslem({id:"bant:", islem:"ver", deger:["Gerçek", ""]});
  assert.equal(local[1].sira,0);
  assert.equal(local[1].olay.deger[0],"Gerçek");
  assert.equal(local[1].olay.ms,undefined);
  assert.match($("#pBagDurum").textContent,/3 komut/);
  await $("#pDurdur").onclick();
  await ctx.provaIslem({islem:"tum"});
  assert.deepEqual(local.map(x=>x.islem),["kontrol","adim","kapat"]);
  const aile = {kod:"SKOR",giris:"$in_skor",cikis:"$out_skor",degisim:"$intra_skor",bant:true,etkin:true};
  const ornek = {transition:{aileler:[aile],uyarilar:[]}};
  ctx.gecisListe(ornek);
  assert.match($("#pGecisBaslik").textContent,/1 etkin INTRA/);
  assert.equal($("#pGecisListe").children.length,1);
  assert.match($("#pGecisUyari").textContent,/END_TIME/);
  ctx.gecisListe({...ornek,director_ms:{"$out_skor":900}});
  assert.equal($("#pGecisUyari").textContent,"");
  ctx.gecisListe({});
  assert.equal($("#pGecisler").hidden,true);
  const kayit = require("node:child_process").execFileSync("python",["-B","-X","utf8","-c",[
    "import json",
    "from pathlib import Path",
    "from vizengine.prova import prova",
    "from vizengine.analiz import analiz_et",
    "m=json.loads(Path('dogrulama/ShowHaber2016-2.tarama.json').read_text(encoding='utf-8-sig'))",
    "a=analiz_et(m)",
    "print(json.dumps(prova(m,a,[dict(islem='ver',id='bant:',deger=['Ornek'])],prova(m,a)['surum'])))"
  ].join("\n")],{cwd:path.join(__dirname,".."),encoding:"utf8"});
  ctx.ornekSonuc = JSON.parse(kayit);
  vm.runInContext("PR.sonuc=ornekSonuc; PR.taslak.clear(); PR.olay=[{islem:'ver',id:'bant:'}]; provaCiz()",ctx);
  ctx.provaSec("bant:");
  assert.equal($("#pGuncelle").hidden,false);
  assert.equal($("#pGuncelle").disabled,false);
  assert.equal($("#pVer").textContent,"TEKRAR VER");
  ctx.provaSec("bant:SONDAKIKA");
  assert.equal($("#pKopyala").hidden,false);
  $("#pKopyala").onclick();
  assert.equal($("#pAlan").children[0].children[0].value,"Ornek");
  assert.match($("#pGecisBaslik").textContent,/5 etkin INTRA/);
  $("#pAra").value = "sondakika";
  $("#pAra").oninput();
  const gorunen = () => $("#pKartlar").children.filter(b => !b.hidden);
  assert.ok(gorunen().some(b => b.dataset.id === "bant:SONDAKIKA"));
  assert.ok(!gorunen().some(b => b.dataset.id === "bant:"));
  $("#pAra").value = "bulunmayan grafik";
  $("#pAra").oninput();
  assert.equal($("#pBulunamadi").hidden, false);
  $("#pAra").value = "";
  $("#pAra").oninput();
  assert.equal(gorunen().length, ctx.ornekSonuc.kartlar.length);
  console.log("Prova arayüzü ve piksel kontrolü geçti.");
})().catch(e=>{console.error(e);process.exitCode=1;});
