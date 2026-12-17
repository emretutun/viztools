"""Derlenen WinForms katman sınıfı için ağsız, sahte taşıyıcılı entegrasyon testi."""
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


class Katman(unittest.TestCase):
    def test_katman_ve_paketler(self):
        sablon = Path(__file__).resolve().parents[1]/"sablon"/"winforms"
        with tempfile.TemporaryDirectory(prefix="viztools_katman_") as gecici:
            d = Path(gecici)
            for dosya in ("RejiMotoru.cs","RejiDavranisi.cs","GecisKatmani.cs"):
                shutil.copyfile(sablon/dosya, d/dosya)
            (d/"NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
            (d/"Deneme.csproj").write_text(
                '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                '<TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings>'
                '<Nullable>enable</Nullable><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
            (d/"Program.cs").write_text(r'''
using __NS__;
using M = __NS__.RejiMotoru;

const string kat = "RENDERER*MAIN_LAYER";
var paketler = new List<string[]>();
var beklemeler = new List<int>();
string yol = "/Test/Pano";
string nesne = "#0";
Task<string[]> Taklit(string[] komut)
{
    paketler.Add(komut);
    if (komut[0].Contains(" SET_OBJECT SCENE*")) nesne = "#42";
    return Task.FromResult(komut.Select(x => x switch {
        "RENDERER*MAIN_LAYER GET_OBJECT" => nesne, "IS_ON_AIR GET" => "1",
        "MAIN_SCENE*LOCATION_PATH GET" => yol,
        _ when x.EndsWith("*END_TIME GET") => "0.850",
        _ when x.EndsWith("*TIME GET") => "0.237",
        _ => "OK" }).ToArray());
}
Task Bekle(int ms) { beklemeler.Add(ms); return Task.CompletedTask; }
void Test(bool kosul, string ad) { if (!kosul) throw new Exception(ad); }
var p = new M.Plan { Oynatma="goster_devam" };
p.Akis.GecisYonetimi = p.Akis.IntraGeri = p.Akis.SonGrafikteBosalt = true;
p.Kartlar.Add("ozel:X",new() { Alan="x", Alanlar=["Text"], Tip=new() {
    Giris="$dir_in_x", Degisim="$dir_intra_x", Cikis="$dir_out_x", Ust="$x" } });
var m = new M(p);
long saat = 0;
async Task Adim(string islem)
{
    var e = new M.Olay { Id="ozel:X", Islem=islem, Deger=[saat.ToString()] };
    saat += 3000;
    using var iletim = new GecisKatmani("/Test/Pano",null,Bekle,false,Taklit);
    var adimlar = m.Kopya().Calistir(e,saat);
    var aday = m.Kopya();
    await iletim.Hazirla(aday,e,adimlar);
    await iletim.Gonder(aday,aday.Calistir(e,saat));
    m = aday;
}
await Adim("ver");
Test(paketler[0][0] == kat+" GET_OBJECT" && paketler[1][0]=="SCENE*/Test/Pano LOAD","load");
Test(paketler.Last().Length==5 && paketler.Last()[2]==kat+"*STAGE START","reset and batch");
await Adim("ver");
Test(beklemeler.SequenceEqual(new[]{237}),"time");
Test(paketler.Any(x=>x[0].EndsWith(" CONTINUE REVERSE")),"reverse");
Test(paketler.Last().Last().EndsWith("dir_in_x CONTINUE"),"restart");
await Adim("guncelle");
Test(paketler.Last().Length == 1 && paketler.Last()[0].Contains("TEXT SET"),"update");
yol = "/Test/Baska";
try { await Adim("al"); throw new Exception("wrong scene"); }
catch(IOException) { Test(m.Aktif.Count==1 && paketler.Last().All(x=>x.EndsWith("GET") || x.EndsWith("GET_OBJECT")),"guard"); }
yol = "/Test/Pano";
await Adim("al");
Test(paketler[^2][0]==kat+"*STAGE STOP" && paketler[^1][0]==kat+" SET_OBJECT","clear");
Test(beklemeler.SequenceEqual(new[]{237,850}),"end time");
''', encoding="utf-8")
            sonuc = subprocess.run(["dotnet","run","--project","Deneme.csproj"],cwd=d,capture_output=True,timeout=90)
            self.assertEqual(sonuc.returncode,0,(sonuc.stdout+sonuc.stderr).decode(errors="replace")[-1300:])
