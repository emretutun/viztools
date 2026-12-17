// node tests/kelebek_web.js [uygulama-analiz.json]
const assert = require("node:assert/strict");
const fs = require("node:fs"), path = require("node:path"), vm = require("node:vm");
const oku = ad => fs.readFileSync(path.join(__dirname,"..","web",ad),"utf8");
const js = oku("uyg.js"), app = oku("app.js");
const adlar = ["TELEFON_KELEBEK","CANLI_ACIKLAMA","CANLI_ACIKLAMA_IKILI_PEN","TEKLI_KUTU_PENCERE"];
const ornek = adlar.map((anahtar,i)=>({anahtar, etiket:anahtar, kaynak:"K/REJI", sahne:"/K/REJI/P/"+anahtar,
  bolum:i?"Grafik Haber":"Pencere Telefon", pencereler:[], foto:i?null:"$foto"}));
const r = process.argv[2] ? JSON.parse(fs.readFileSync(process.argv[2],"utf8")) :
  {kelebek_adaylari:ornek,sahne_adi:"KJ",sahne_yolu:"/K/REJI/KJ/KJ"};
const UYG = {kelebekAday:r.kelebek_adaylari,liste:r.liste,kelSecili:0};
const MODEL = {scene:{name:r.sahne_adi,path:r.sahne_yolu,scanned_at:"1"}};
function el(tag,cls,textContent) {
  return {tag,cls,textContent,style:{},children:[],value:"",
    appendChild(x){this.children.push(x);}, prepend(x){this.children.unshift(x);},
    set innerHTML(v){this.children=[];},querySelector(){return null;},
    click(){this.onclick();}};
}
const dom = {}, $ = k => dom[k] ||= el("div");
const ctx = vm.createContext({UYG,MODEL,el,$,OZ_RENK:{LimeGreen:"#0f0"},document:{createElement:el},uygulamaOzeti(){},onizlemeIste(){},
  toast(s,hata){assert.ok(!hata,s);},gorunumSec(g){UYG.gorunum=g;},olcekHesapla(){return 1;}});
const parca = (a,b)=>js.slice(js.indexOf(a),js.indexOf(b,js.indexOf(a)));
vm.runInContext(app.match(/const araMetin = .*;/)[0]+"\n"+
  parca("const kid =", "// ---------------------------------------------------------------- onizleme")+
  parca("function planKelebekler", "function grafikSayfaBoya")+
  parca("function kelebekBoya", "function gorunumSec")+
  parca("function planKur", "function rejiHazirla"),ctx);
function ekle(ad) {
  ctx.kelebekCiz();
  const satir = $("#uKelebekler").children.find(d=>d.children.some(b=>b.textContent==="Adıyla ekle"));
  satir.children[0].value=ad;
  satir.children[1].click();
}
ekle(adlar.join(", "));
assert.equal(UYG.gorunum,"kelebek");
ekle("telefon_kelebek");
ekle("telefon kelebek");
const liste=ctx.planKelebekler();
assert.equal(liste.length,4);
assert.ok(liste.every(k=>k.sahne && k.sahne.endsWith("/"+k.anahtar)));
const tel=liste.find(k=>k.anahtar===adlar[0]);
assert.equal(tel.foto,"$foto");
assert.equal(liste[UYG.kelSecili],liste.find(k=>k.anahtar===adlar[0]));
const kutu=el("div");
ctx.grafikPencereBoya(kutu);
assert.deepEqual(kutu.children[0].children.map(b=>b.textContent),["Kelebek",...new Set(liste.map(k=>k.bolum))]);
UYG.grSekme="Pencere Telefon";
ctx.grafikPencereBoya(kutu);
assert.ok(kutu.children[1].children.some(c=>c.textContent==="TELEFON FOTOĞRAFI"));
const diger={...tel,sahne:"/B/P/TELEFON_KELEBEK",kaynak:"B"};
assert.ok(ctx.kelebekBul(tel.anahtar,"",[tel,diger]).hata);
assert.equal(ctx.kelebekBul(tel.anahtar,"/B/P",[tel,diger]).k,diger);
assert.equal(ctx.kelebekBul(tel.anahtar,"B/P",[tel,diger]).k,diger);
const tarama=UYG.kelebekAday.find(k=>k.sahne===tel.sahne);
UYG.kelebekKaynak=tarama.kaynak;
assert.ok(ctx.kelebekBul(tel.anahtar,"",[diger]).hata);
assert.equal(ctx.kelebekBul(tel.anahtar,"",[tarama,diger]).k,tarama);
UYG.kelebekKaynak="";
assert.equal(ctx.kelebekBul("2LI_ESIT","",[]).k.adet,2);
assert.equal(ctx.kelebekKlasoru("K/REJI/P/"),"/K/REJI/P");
UYG.proje={kj:r.sahne_adi,damga:"1",sahne:r.sahne_yolu,kelebekler:liste,grafikler:[],programlar:[]};
UYG.kelebekSecili=null;
assert.equal(ctx.planKelebekler().length,4);
ctx.kelebekIsaretle(tel,false);
assert.equal(ctx.planKelebekler().length,3);
ekle(tel.sahne);
assert.equal(ctx.planKelebekler().length,4);
if (process.argv[2]) {
  if (r.sahneler) {
    ctx.PROJE={sonuc:r.sahneler,programlar:[]};
    vm.runInContext(app.slice(app.indexOf("function projeAdaylari"),app.indexOf("function programSatiri")),ctx);
    const p=ctx.programOnerileri(ctx.projeAdaylari()).find(p=>p.kj.ad===r.sahne_adi);
    Object.assign(UYG.proje,ctx.programPlani(p));
    UYG.kelebekSecili=null;
    assert.ok(adlar.every(ad=>ctx.planKelebekler().some(k=>k.anahtar===ad)));
  }
  const plan=ctx.planKur();
  plan.kelebekler=ctx.planKelebekler();
  ctx.projeEkleri(plan);
  process.stdout.write(JSON.stringify({...plan,sahne:r.sahne_yolu,uygulama:"Prova",namespace:"Prova"}));
} else console.log("Kelebek seçimi ve önizleme geçti.");
