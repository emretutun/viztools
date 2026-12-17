using System.Text.Json;
using __NS__;

try
{
    using var belge = JsonDocument.Parse(Console.In.ReadToEnd());
    var kok = belge.RootElement;
    var motor = RejiMotoru.Oku(kok.GetProperty("plan").GetRawText());
    var olaylar = kok.GetProperty("olaylar").Deserialize<RejiMotoru.Olay[]>(RejiMotoru.Json)!;
    var adimlar = new List<List<RejiMotoru.Adim>>();
    var notlar = new List<string>();
    long zaman = 0;
    foreach (var olay in olaylar)
    {
        zaman += olay.Ms ?? 2000;
        var lst = motor.Calistir(olay,zaman);
        adimlar.Add(lst.ToList());
        notlar.Add(motor.Not);
        zaman += lst.Sum(x => x.Ms);
    }
    Console.Write(JsonSerializer.Serialize(new { adimlar, notlar, aktif = motor.Aktif.Values,
        fon = motor.SeciliFon, zaman }, RejiMotoru.Json));
}
catch (Exception e)
{
    Console.Error.Write(e.Message);
    return 1;
}
return 0;
