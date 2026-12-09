// Program.cs
// In questo file c'è la prova completa da terminale: carico un colloquio di esempio, lo valuto, calcolo il voto,
// genero il report e salvo riepilogo (TXT, Word, PDF), report e registro di controllo nella cartella out/.
// Senza opzioni uso un modello finto (niente chiave, niente quota). Con --reale uso Gemini: la chiave si legge
// dalla variabile d'ambiente GEMINI_API_KEY e non viene mai stampata.
//
// Uso:
//   dotnet run --project harness/valutazione/demo/Valutazione.Demo                 (senza chiave)
//   dotnet run --project harness/valutazione/demo/Valutazione.Demo -- --reale      (con Gemini)
//   ... -- --colloquio mio-colloquio.json --out cartella

using System.Text;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Valutazione.Demo;

Console.OutputEncoding = Encoding.UTF8;
var opzioni = args.ToList();
string? Valore(string nome) { var i = opzioni.IndexOf(nome); return i >= 0 && i + 1 < opzioni.Count ? opzioni[i + 1] : null; }

var baseDir = AppContext.BaseDirectory;
var reale = opzioni.Contains("--reale");
var fileColloquio = Valore("--colloquio") ?? Path.Combine(baseDir, "colloquio-esempio.json");
var cartellaOut = Valore("--out") ?? Path.Combine(Directory.GetCurrentDirectory(), "out");
Directory.CreateDirectory(cartellaOut);

var config = CaricatoreConfig.Carica(Path.Combine(baseDir, "config"));
var serializzatore = JsonSerializer.Create(new JsonSerializerSettings
{
    ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver { NamingStrategy = new Newtonsoft.Json.Serialization.SnakeCaseNamingStrategy() }
});
var colloquio = JObject.Parse(File.ReadAllText(fileColloquio));
var profilo = colloquio["profilo"]!.ToObject<Profilo>(serializzatore)!;
var turni = colloquio["turni"]!.ToObject<List<Turno>>(serializzatore)!;

// Controllo il profilo come farebbe la schermata iniziale: se c'è un errore lo mostro e mi fermo.
var errori = ValidatoreProfilo.Verifica(profilo, config);
if (errori.Count > 0)
{
    Console.WriteLine("Il profilo non è valido:");
    errori.ForEach(e => Console.WriteLine(" - " + e));
    return 1;
}

IModelClient client;
try
{
    client = reale ? FabbricaClient.DaConfig(config.Modello) : new ModelloDemo();
}
catch (InvalidOperationException e)
{
    Console.WriteLine(e.Message);
    return 1;
}

Console.WriteLine($"Modello: {(reale ? "Gemini (" + string.Join(", ", config.Modello.Modelli) + ")" : "finto, senza chiave")}");
Console.WriteLine($"Corso: {profilo.CorsoId} · Turni: {turni.Count}");
Console.WriteLine("Valuto il colloquio...");

var percorsoAudit = Path.Combine(cartellaOut, "audit.jsonl");
using (var scrittore = new StreamWriter(percorsoAudit, append: false, Encoding.UTF8))
{
    var sessione = new SessioneValutazione(client, config,
        File.ReadAllText(Path.Combine(baseDir, "prompts", "valutatore.md")),
        File.ReadAllText(Path.Combine(baseDir, "prompts", "report.md")),
        new RegistroAudit(scrittore));
    var risultato = await sessione.ConcludiAsync(profilo, turni);

    File.WriteAllText(Path.Combine(cartellaOut, "riepilogo.txt"), risultato.Riepilogo, Encoding.UTF8);
    File.WriteAllText(Path.Combine(cartellaOut, "report.json"), JsonConvert.SerializeObject(risultato.Report, Formatting.Indented), Encoding.UTF8);
    // Lo stesso riepilogo anche in Word e PDF: il contenuto viene dagli stessi blocchi del testo.
    var blocchi = Riepilogo.Blocchi(turni, risultato.Valutazioni, risultato.Report);
    File.WriteAllBytes(Path.Combine(cartellaOut, "riepilogo.docx"), EsportaDocx.Crea(blocchi));
    File.WriteAllBytes(Path.Combine(cartellaOut, "riepilogo.pdf"), EsportaPdf.Crea(blocchi, FontPdf.DaCartella(Path.Combine(baseDir, "fonts"))));

    Console.WriteLine();
    foreach (var v in risultato.Valutazioni)
        Console.WriteLine($"  {v.TurnoId}: {v.Stato} " + string.Join(" ", v.Punteggi.Select(p => $"{p.Criterio}={p.Punteggio?.ToString() ?? "-"}")));
    Console.WriteLine();
    Console.WriteLine($"Voto: {risultato.Esito.Voto?.ToString() ?? "-"}/10 · Livello: {risultato.Esito.Livello ?? "-"}" +
                      (risultato.Report.DiRiserva ? " · report di riserva" : ""));
    Console.WriteLine(risultato.Report.FraseVoto);
}

Console.WriteLine();
Console.WriteLine($"File salvati in {cartellaOut}: riepilogo.txt, riepilogo.docx, riepilogo.pdf, report.json, audit.jsonl");
return 0;
