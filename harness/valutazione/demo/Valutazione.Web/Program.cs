// Program.cs
// In questo file c'è il simulatore web da provare sul PC: una piccola app locale che serve la pagina (wwwroot/) e
// risponde alle sue richieste usando la libreria di valutazione. Flusso: configurazione → domande del recruiter →
// valutazione, report e riepilogo da salvare. Con GEMINI_API_KEY usa Gemini; senza chiave usa domande e valutazioni
// di prova, così la demo funziona anche offline. È una bozza: domande e interazioni arriveranno dall'harness (ruoli A e B).
//
// Avvio:  dotnet run --project harness/valutazione/demo/Valutazione.Web    poi apri http://localhost:5080

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Valutazione.Demo;
using Valutazione.Web;

const string Indirizzo = "http://localhost:5080";
var baseDir = AppContext.BaseDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = baseDir, WebRootPath = Path.Combine(baseDir, "wwwroot") });
builder.WebHost.UseUrls(Indirizzo);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// --- Configurazione caricata una volta all'avvio ---
var config = CaricatoreConfig.Carica(Path.Combine(baseDir, "config"));
string Leggi(params string[] parti) => File.ReadAllText(Path.Combine(new[] { baseDir }.Concat(parti).ToArray()));
var promptValutatore = Leggi("prompts", "valutatore.md");
var promptReport = Leggi("prompts", "report.md");
var font = FontPdf.DaCartella(Path.Combine(baseDir, "fonts"));

// Scelgo il modello: Gemini se c'è la chiave (e non l'ho disattivato), altrimenti il modello di prova.
var chiave = Environment.GetEnvironmentVariable(FabbricaClient.VariabileChiaveGemini);
var conAi = !string.IsNullOrWhiteSpace(chiave) && Environment.GetEnvironmentVariable("VALUTAZIONE_SENZA_AI") != "1";
IModelClient client = conAi ? FabbricaClient.DaConfig(config.Modello) : new ModelloDemo();
var recruiter = new Recruiter(conAi ? client : null, Leggi("domande-bozza.md"));

var paure = new[] { ("ansia_blocco", "Bloccarmi per l'ansia"), ("domande_tecniche", "Le domande tecniche"), ("parlare_di_se", "Parlare di me"), ("domande_scomode", "Le domande scomode") };
var obiettivi = new[] { ("gestire_ansia", "Gestire l'ansia"), ("raccontare_progetti", "Raccontare bene i miei progetti"), ("colloquio_reale", "Prepararmi a un colloquio vero") };

// I CV di prova (inventati) li leggo dalla cartella cv-test: la pagina li mostra per intero prima di sceglierli.
var cvTest = Directory.GetFiles(Path.Combine(baseDir, "cv-test"), "cv-*.json").OrderBy(f => f)
    .ToDictionary(f => Path.GetFileName(f)!, f => JsonDocument.Parse(File.ReadAllText(f)).RootElement.Clone());
var profiliDemo = JsonDocument.Parse(Leggi("profili-demo.json")).RootElement.GetProperty("profili").Clone();

var colloqui = new ConcurrentDictionary<string, Colloquio>();
var cartellaOut = Path.Combine(Directory.GetCurrentDirectory(), "out");
Directory.CreateDirectory(cartellaOut);
var bloccoAudit = new object();

app.MapGet("/api/config", () => Results.Ok(new
{
    modalita = conAi ? "gemini" : "prova",
    modello = conAi ? config.Modello.Modelli.FirstOrDefault() : "domande e valutazioni di prova",
    corsi = config.Corsi.Select(c => new { c.Id, c.Nome, c.Famiglia, c.Posizione }),
    maxPuntiForza = config.Opzioni.MaxPuntiForza,
    puntiForza = config.Corsi.Select(c => c.Famiglia).Distinct().ToDictionary(f => f, f => config.Opzioni.PuntiForzaPer(f)),
    paure = paure.Select(x => new { id = x.Item1, etichetta = x.Item2 }),
    obiettivi = obiettivi.Select(x => new { id = x.Item1, etichetta = x.Item2 }),
    cvTest = cvTest.Select(kv => new
    {
        file = kv.Key,
        nome = kv.Value.GetProperty("nome").GetString() + " " + kv.Value.GetProperty("cognome").GetString()![0] + ".",
        corso = kv.Value.GetProperty("corso").GetString(),
        eta = kv.Value.GetProperty("eta").GetInt32()
    }),
    profiliDemo
}));

app.MapGet("/api/cv-test/{file}", (string file) => cvTest.TryGetValue(file, out var cv) ? Results.Ok(cv) : Results.NotFound());

app.MapPost("/api/colloquio", async (ProfiloInput input, CancellationToken ct) =>
{
    var profilo = input.ComeProfilo(cvTest);
    var errori = ValidatoreProfilo.Verifica(profilo, config);
    if (errori.Count > 0) return Results.BadRequest(new { errori });

    var corso = config.Corsi.First(c => c.Id == profilo.CorsoId);
    var c = new Colloquio(profilo, corso, Recruiter.Piano(Math.Clamp(input.Domande, 4, 6)),
        config.Opzioni.PuntiForzaPer(corso.Famiglia).Where(o => profilo.PuntiForza.Contains(o.Id)).Select(o => o.Etichetta).ToList());
    colloqui[c.Id] = c;
    var domanda = await recruiter.ProssimaAsync(profilo, corso, c.PuntiForza, c.Turni, c.Piano[0], ct);
    c.DomandaCorrente = domanda;
    return Results.Ok(new { id = c.Id, saluto = $"Ciao {profilo.Nome}, piacere. Iniziamo con calma.", domanda, indice = 1, totale = c.Piano.Count, fase = c.Piano[0].Nome });
});

app.MapPost("/api/colloquio/{id}/risposta", async (string id, RispostaInput input, CancellationToken ct) =>
{
    if (!colloqui.TryGetValue(id, out var c)) return Results.NotFound();
    var indice = c.Turni.Count;
    if (indice >= c.Piano.Count) return Results.BadRequest(new { errori = new[] { "Il colloquio è già finito." } });
    c.Turni.Add(new Turno { Id = $"t{indice + 1}", Fase = c.Piano[indice].Nome, TipoDomanda = c.Piano[indice].Tipo, Domanda = c.DomandaCorrente, Risposta = (input.Testo ?? "").Trim() });
    if (c.Turni.Count == c.Piano.Count) return Results.Ok(new { fine = true });

    var fase = c.Piano[c.Turni.Count];
    c.DomandaCorrente = await recruiter.ProssimaAsync(c.Profilo, c.Corso, c.PuntiForza, c.Turni, fase, ct);
    return Results.Ok(new { fine = false, domanda = c.DomandaCorrente, indice = c.Turni.Count + 1, totale = c.Piano.Count, fase = fase.Nome });
});

app.MapPost("/api/colloquio/{id}/concludi", async (string id, CancellationToken ct) =>
{
    if (!colloqui.TryGetValue(id, out var c)) return Results.NotFound();
    if (c.Risultato is null)
    {
        // Il registro va in out/audit.jsonl; scrivo in memoria e poi aggiungo al file, così più colloqui non si mescolano.
        var sw = new StringWriter();
        var sessione = new SessioneValutazione(client, config, promptValutatore, promptReport, new RegistroAudit(sw));
        c.Risultato = await sessione.ConcludiAsync(c.Profilo, c.Turni, ct);
        lock (bloccoAudit) File.AppendAllText(Path.Combine(cartellaOut, "audit.jsonl"), sw.ToString(), Encoding.UTF8);
    }
    var r = c.Risultato;
    return Results.Ok(new
    {
        report = r.Report,
        esito = r.Esito,
        turni = c.Turni.Select(t => new { t.Id, t.Domanda, t.Risposta }),
        valutazioni = r.Valutazioni.Select(v => new { v.TurnoId, v.Stato, v.Motivo, punteggi = v.Punteggi.Select(p => new { p.Criterio, p.Punteggio, p.Motivazione }) })
    });
});

app.MapGet("/api/colloquio/{id}/riepilogo.{formato}", (string id, string formato) =>
{
    if (!colloqui.TryGetValue(id, out var c) || c.Risultato is null) return Results.NotFound();
    var blocchi = Riepilogo.Blocchi(c.Turni, c.Risultato.Valutazioni, c.Risultato.Report);
    var nome = $"riepilogo-colloquio-{DateTime.Now:yyyyMMdd-HHmm}.{formato}";
    return formato switch
    {
        "txt" => Results.File(Encoding.UTF8.GetBytes(c.Risultato.Riepilogo), "text/plain; charset=utf-8", nome),
        "docx" => Results.File(EsportaDocx.Crea(blocchi), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", nome),
        "pdf" => Results.File(EsportaPdf.Crea(blocchi, font), "application/pdf", nome),
        _ => Results.NotFound()
    };
});

Console.WriteLine($"Interview Simulator (bozza) pronto su {Indirizzo}");
Console.WriteLine(conAi ? $"Modello: Gemini ({string.Join(", ", config.Modello.Modelli)})" : "Modalità di prova: nessuna chiave Gemini, domande e valutazioni di esempio.");
Console.WriteLine("Per chiudere: Ctrl+C");
// Provo ad aprire il browser da solo (su PC); se non riesco, basta aprire l'indirizzo a mano.
if (Environment.GetEnvironmentVariable("VALUTAZIONE_NON_APRIRE") != "1")
    try { Process.Start(new ProcessStartInfo(Indirizzo) { UseShellExecute = true }); } catch { }
app.Run();

// --- Tipi di supporto ---

namespace Valutazione.Web
{
    /// <summary>Un colloquio in corso: profilo, piano delle domande, turni già fatti e, alla fine, il risultato.</summary>
    public class Colloquio
    {
        public string Id { get; } = Guid.NewGuid().ToString("N")[..12];
        public Profilo Profilo { get; }
        public Corso Corso { get; }
        public IReadOnlyList<Fase> Piano { get; }
        public List<string> PuntiForza { get; }
        public List<Turno> Turni { get; } = new();
        public string DomandaCorrente { get; set; } = "";
        public RisultatoSessione? Risultato { get; set; }

        public Colloquio(Profilo profilo, Corso corso, IReadOnlyList<Fase> piano, List<string> puntiForza)
        {
            Profilo = profilo; Corso = corso; Piano = piano; PuntiForza = puntiForza;
        }
    }

    public class RispostaInput { public string? Testo { get; set; } }

    /// <summary>Quello che la pagina invia alla partenza: lo trasformo nel Profilo della libreria.</summary>
    public class ProfiloInput
    {
        public string Nome { get; set; } = "";
        public string Iniziale { get; set; } = "";
        public string CorsoId { get; set; } = "";
        public int? Anno { get; set; }
        public string Forma { get; set; } = "";
        public string Livello { get; set; } = "";
        public List<string> PuntiForza { get; set; } = new();
        public List<string> Paure { get; set; } = new();
        public string? PauraLibera { get; set; }
        public string? Obiettivo { get; set; }
        public string? ObiettivoLibero { get; set; }
        public string? CvTest { get; set; }
        public string? Competenze { get; set; }
        public string? Progetto { get; set; }
        public string? Esperienza { get; set; }
        public bool Consenso { get; set; }
        public int Domande { get; set; } = 6;

        public Profilo ComeProfilo(IReadOnlyDictionary<string, JsonElement> cvTest)
        {
            DatiCv? cv = null;
            // Un CV di test è già "confermato": lo studente l'ha letto nella pagina prima di sceglierlo.
            if (CvTest != null && cvTest.TryGetValue(CvTest, out var e))
            {
                List<string> L(string nome) => e.GetProperty(nome).EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                cv = new DatiCv { Competenze = L("competenze"), Esperienze = L("esperienze"), Progetti = L("progetti"), Formazione = L("formazione"), Confermati = true };
            }
            else if (!string.IsNullOrWhiteSpace((Competenze ?? "") + (Progetto ?? "") + (Esperienza ?? "")))
            {
                cv = EstrattoreCv.DaCampiManuali(Competenze ?? "", Progetto ?? "", Esperienza ?? "");
            }
            return new Profilo
            {
                Nome = Nome.Trim(), InizialeCognome = Iniziale.Trim(), CorsoId = CorsoId, Anno = Anno, Forma = Forma, Livello = Livello,
                PuntiForza = PuntiForza, Paure = Paure, PauraLibera = Vuoto(PauraLibera), Obiettivo = Vuoto(Obiettivo), ObiettivoLibero = Vuoto(ObiettivoLibero),
                Cv = cv, Consenso = Consenso
            };
        }

        private static string? Vuoto(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}
