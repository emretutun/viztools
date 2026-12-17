// node tests/program_web.js
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");
const oku = ad => fs.readFileSync(path.join(__dirname,"..","web",ad),"utf8");
const app = oku("app.js"), uyg = oku("uyg.js");
const PROJE = {sonuc:[],programlar:[]};
const UYG = {}, MODEL = {scene:{name:"ANA_KJ",path:"/A/KJ/ANA_KJ",scanned_at:"1"}};
const ortam = {PROJE,UYG,MODEL};
vm.createContext(ortam);
vm.runInContext(app.slice(app.indexOf("function projeAdaylari"),app.indexOf("function programSatiri"))+
                uyg.slice(uyg.indexOf("function projeGecerli"),uyg.indexOf("function kelebekPlan")),ortam);
function sahne(klasor,ad,tur) {
  const yol=klasor+"/"+ad;
  return {klasor,ad,tur,yol,tarama:yol+".json",kalem:{sahne:yol}};
}
const ana=sahne("/A/KJ","ANA_KJ","kj"), ek=sahne("/A/PROGRAMLAR/P","ANA_KJ","kj");
const grafik=sahne("/A/G","Skor","grafik"), kel=sahne("/A/K","İkili","kelebek");
PROJE.sonuc=[ek,ana,grafik,kel];
assert.equal(ortam.projeAdaylari()[0],ana);
const eski=sahne(ek.klasor,"OZEL_KJ_v1","kj"), yeni=sahne(ek.klasor,"OZEL_KJ_v12","kj");
const yerel=sahne(ek.klasor,"FLOT","grafik");
PROJE.sonuc.push(eski,yeni,yerel);
const oneriler=ortam.programOnerileri(ortam.projeAdaylari());
assert.equal(oneriler.length,2);
assert.equal(oneriler[0].kj,ana);
assert.equal(oneriler[1].kj,yeni);
assert.equal(oneriler[0].haric.has(yerel.yol),true);
assert.equal(oneriler[1].haric.has(yerel.yol),false);
PROJE.sonuc=[ek,ana,grafik,kel];
const ilk=ortam.yeniProgram(ana), ikinci=ortam.yeniProgram(ek);
ikinci.ad="Akşam";
ikinci.haric.add(grafik.yol);
ilk.haric.add(kel.yol);
UYG.proje={...ortam.programPlani(ilk),kj:ana.ad,damga:"1",programlar:[ortam.programPlani(ikinci)]};
const p={};
ortam.projeEkleri(p);
assert.equal(p.programlar[0].tarama,ek.tarama);
assert.equal(p.programlar[0].grafikler.length,0);
assert.equal(p.programlar[0].kelebekler[0].sahne,kel.yol);
assert.equal(p.grafikler[0].sahne,grafik.yol);
assert.equal(p.kelebekler.length,0);
MODEL.scene.path=ek.yol;
assert.equal(ortam.projeGecerli(),null);
MODEL.scene.path=ana.yol;
MODEL.scene.scanned_at="2";
assert.equal(ortam.projeGecerli(),null);
console.log("Program seçimi ve sahne ayrımı tamam.");
