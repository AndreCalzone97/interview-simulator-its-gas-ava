// Program.cs
// In questo file c'è il simulatore web da provare sul PC: una piccola app locale che serve la pagina (wwwroot/) e
// risponde alle sue richieste usando la libreria di valutazione. Flusso: configurazione → domande del recruiter →
// valutazione, report e riepilogo da salvare. Con GEMINI_API_KEY usa Gemini; senza chiave usa domande e valutazioni
// di prova, così la demo funziona anche offline. Le domande le prepara il ConduttoreColloquio della libreria (fasi, stile,
// difficoltà, controlli); ogni risposta contiene anche "turno", il messaggio JSON concordato per il recruiter 3D in Unreal.
//
// Avvio:  dotnet run --project harness/valutazione/demo/Valutazione.Web    (oppure il pacchetto Windows: InterviewSimulator.exe)
// La chiave Gemini si può dare con la variabile GEMINI_API_KEY oppure incollarla nella pagina: resta solo in memoria.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Conversazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Valutazione.Demo;
using Valutazione.Web;

// Uso la porta 5080; se è occupata (per esempio il simulatore è già aperto) provo le successive.
var porta = Enumerable.Range(5080, 11).FirstOrDefault(PortaLibera);
if (porta == 0) { Console.WriteLine("Nessuna porta libera tra 5080 e 5090: chiudi le altre finestre del simulatore e riprova."); return; }
var Indirizzo = $"http://localhost:{porta}";
var baseDir = AppContext.BaseDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = baseDir, WebRootPath = Path.Combine(baseDir, "wwwroot") });
builder.WebHost.UseUrls(Indirizzo);
// Rispondo solo a "localhost": una pagina esterna che prova a chiamare il simulatore con un altro nome viene rifiutata.
builder.Configuration["AllowedHosts"] = "localhost";
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();
app.UseDefaultFiles();
// Aggiungo il tipo dei modelli 3D (.glb, ufficio e recruiter del gruppo AVA): senza questa riga il server non li servirebbe.
var tipiFile = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
tipiFile.Mappings[".glb"] = "model/gltf-binary";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = tipiFile });

// --- Configurazione caricata una volta all'avvio ---
var config = CaricatoreConfig.Carica(Path.Combine(baseDir, "config"));
string Leggi(params string[] parti) => File.ReadAllText(Path.Combine(new[] { baseDir }.Concat(parti).ToArray()));
var promptValutatore = Leggi("prompts", "valutatore.md");
var promptReport = Leggi("prompts", "report.md");
var font = FontPdf.DaCartella(Path.Combine(baseDir, "fonts"));

// Lo stato dell'AI si può cambiare mentre il programma è aperto (chiave incollata nella pagina):
// lo tengo in un unico oggetto che sostituisco tutto insieme, così nessuna richiesta vede metà vecchio e metà nuovo.
var promptDomande = Leggi("prompts", "recruiter.md");
var conv = ConfigConversazione.Carica(Path.Combine(baseDir, "config"));
var http = new HttpClient();
StatoAi CreaStato(string? chiave)
{
    if (string.IsNullOrWhiteSpace(chiave) || Environment.GetEnvironmentVariable("VALUTAZIONE_SENZA_AI") == "1")
        return new StatoAi(false, new ModelloDemo(), new ConduttoreColloquio(null, promptDomande, conv), null, null);
    var client = FabbricaClient.DaConfig(config.Modello, _ => chiave, http);
    return new StatoAi(true, client, new ConduttoreColloquio(client, promptDomande, conv),
        new TrascrittoreGemini(http, chiave!, config.Modello.Modelli),
        config.Modello.ModelliVoce.Count > 0 ? new VoceGemini(http, chiave!, config.Modello.ModelliVoce, config.Modello.Voce) : null);
}
var ai = CreaStato(Environment.GetEnvironmentVariable(FabbricaClient.VariabileChiaveGemini));
var cacheVoce = new ConcurrentDictionary<string, byte[]>();

var paure = new[] { ("ansia_blocco", "Bloccarmi per l'ansia"), ("domande_tecniche", "Le domande tecniche"), ("parlare_di_se", "Parlare di me"), ("domande_scomode", "Le domande scomode") };
var obiettivi = new[] { ("gestire_ansia", "Gestire l'ansia"), ("raccontare_progetti", "Raccontare bene i miei progetti"), ("colloquio_reale", "Prepararmi a un colloquio vero") };

// I CV di prova (inventati) li leggo dalla cartella cv-test: la pagina li mostra per intero prima di sceglierli.
var cvTest = Directory.GetFiles(Path.Combine(baseDir, "cv-test"), "cv-*.json").OrderBy(f => f)
    .ToDictionary(f => Path.GetFileName(f)!, f => JsonDocument.Parse(File.ReadAllText(f)).RootElement.Clone());
var profiliDemo = JsonDocument.Parse(Leggi("profili-demo.json")).RootElement.GetProperty("profili").Clone();

var colloqui = new ConcurrentDictionary<string, Colloquio>();
// Il registro di controllo va nella cartella dati dell'utente (es. %LOCALAPPDATA%\InterviewSimulator), non nella cartella
// del progetto: Documenti e OneDrive possono essere protetti da Windows e bloccare la scrittura.
var cartellaOut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InterviewSimulator");
var bloccoAudit = new object();
// Scrivo nel registro di controllo senza mai bloccare il colloquio: se Windows impedisce di scrivere, lo segnalo e vado avanti.
void ScriviAudit(string righe)
{
    try
    {
        Directory.CreateDirectory(cartellaOut);
        lock (bloccoAudit) File.AppendAllText(Path.Combine(cartellaOut, "audit.jsonl"), righe, Encoding.UTF8);
    }
    catch (Exception e) { Console.WriteLine("Registro di controllo non salvato: " + e.GetType().Name); }
}
void RegistraTurno(Colloquio c, EsitoTurno e)
{
    var sw = new StringWriter();
    new RegistroAudit(sw).Scrivi(ai.Recruiter.PerAudit(c.Id, e));
    ScriviAudit(sw.ToString());
}
// Il turno per Unreal lo mando con i nomi dei campi in snake_case, come nel contratto (config/turno-recruiter.schema.json).
// Uso un dizionario perché il resto della risposta resta con i nomi che la pagina già usa.
static Dictionary<string, object> Contratto(TurnoRecruiter t) => new()
{
    ["versione_schema"] = t.VersioneSchema, ["indice"] = t.Indice, ["totale"] = t.Totale, ["fase"] = t.Fase, ["tipo_domanda"] = t.TipoDomanda,
    ["testo_da_pronunciare"] = t.TestoDaPronunciare, ["domanda"] = t.Domanda, ["segnale_avatar"] = t.SegnaleAvatar,
    ["fine_colloquio"] = t.FineColloquio, ["fonte"] = t.Fonte, ["stile"] = t.Stile, ["difficolta"] = t.Difficolta
};

app.MapGet("/api/config", () => Results.Ok(new
{
    modalita = ai.ConAi ? "gemini" : "prova",
    modello = ai.ConAi ? config.Modello.Modelli.FirstOrDefault() : "domande e valutazioni di prova",
    voceAi = ai.Voce != null,
    criteri = config.Rubrica.Criteri.Select(c => new { c.Id, c.Nome }),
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
    profiliDemo,
    stili = conv.Stili.Select(s => new { s.Id, s.Nome, s.Tono }),
    difficolta = conv.Difficolta.Select(d => new { d.Id, d.Nome }),
    versioneConversazione = conv.Versione
}));

// La chiave incollata nella pagina: la tengo solo in memoria finché il programma è aperto, non la scrivo da nessuna parte.
app.MapPost("/api/chiave", (ChiaveInput input) =>
{
    var chiave = (input.Chiave ?? "").Trim();
    if (chiave.Length < 20 || chiave.Length > 200 || chiave.Any(char.IsWhiteSpace))
        return Results.BadRequest(new { errori = new[] { "La chiave non sembra valida: copiala di nuovo da Google AI Studio." } });
    ai = CreaStato(chiave);
    cacheVoce.Clear();
    return Results.Ok(new { modalita = "gemini" });
});
app.MapDelete("/api/chiave", () => { ai = CreaStato(null); cacheVoce.Clear(); return Results.Ok(new { modalita = "prova" }); });

// Dettatura per tutti i browser: la pagina registra la voce, la converte in WAV e me la manda; la fa trascrivere a Gemini.
app.MapPost("/api/trascrivi", async (HttpRequest req, string? colloquio, CancellationToken ct) =>
{
    var stato = ai;
    // Accetto solo audio WAV dichiarato: un altro sito aperto nel browser non può mandare richieste così senza permesso.
    if (!string.Equals(req.ContentType, "audio/wav", StringComparison.OrdinalIgnoreCase)) return Results.StatusCode(415);
    if (stato.Trascrittore is null) return Results.Json(new { errore = "La dettatura con l'AI richiede la chiave Gemini." }, statusCode: 409);
    using var ms = new MemoryStream();
    await req.Body.CopyToAsync(ms, ct);
    // Passo come aiuto i termini del corso e del CV: così "Docker", "RAG" o "dataset" vengono scritti giusti.
    var termini = new List<string>();
    if (colloquio != null && colloqui.TryGetValue(colloquio, out var cc))
    {
        termini.AddRange(new[] { cc.Corso.Nome, cc.Corso.Posizione });
        if (conv.Glossario.TryGetValue(cc.Corso.Famiglia, out var glossario)) termini.AddRange(glossario);
        if (cc.Profilo.Cv != null) termini.AddRange(cc.Profilo.Cv.Competenze);
    }
    var testo = await stato.Trascrittore.TrascriviAsync(ms.ToArray(), termini, ct);
    return testo is null ? Results.Json(new { errore = "Non sono riuscito a trascrivere l'audio: riprova o scrivi la risposta." }, statusCode: 502) : Results.Ok(new { testo });
});

// Voce del recruiter con Gemini: 204 vuol dire "usa la voce del browser". Tengo in memoria le frasi già lette.
app.MapPost("/api/voce", async (VoceInput input, CancellationToken ct) =>
{
    var stato = ai;
    var testo = (input.Testo ?? "").Trim();
    if (stato.Voce is null || testo.Length == 0) return Results.NoContent();
    if (!cacheVoce.TryGetValue(testo, out var wav))
    {
        // Tengo in memoria solo l'audio riuscito: un errore passeggero (es. quota al minuto) si riprova la volta dopo.
        wav = await stato.Voce.LeggiAsync(testo, ct);
        if (wav is null) return Results.NoContent();
        cacheVoce[testo] = wav;
    }
    return Results.File(wav, "audio/wav");
});

app.MapGet("/api/cv-test/{file}", (string file) => cvTest.TryGetValue(file, out var cv) ? Results.Ok(cv) : Results.NotFound());

app.MapPost("/api/colloquio", async (ProfiloInput input, CancellationToken ct) =>
{
    // Unreal (o un'altra app) può partire da un profilo demo già pronto indicando solo il suo id, per esempio "luca".
    if (input.ProfiloDemo != null && !input.DaProfiloDemo(profiliDemo))
        return Results.BadRequest(new { errori = new[] { $"Il profilo demo '{input.ProfiloDemo}' non esiste." } });
    if (input.CvTest != null && !cvTest.ContainsKey(input.CvTest))
        return Results.BadRequest(new { errori = new[] { "Il CV di test scelto non esiste più: scegline un altro." } });
    var profilo = input.ComeProfilo(cvTest);
    var errori = ValidatoreProfilo.Verifica(profilo, config);
    if (errori.Count > 0) return Results.BadRequest(new { errori });

    var corso = config.Corsi.First(c => c.Id == profilo.CorsoId);
    var c = new Colloquio(profilo, corso, conv.Piano(input.Domande),
        config.Opzioni.PuntiForzaPer(corso.Famiglia).Where(o => profilo.PuntiForza.Contains(o.Id)).Select(o => o.Etichetta).ToList(),
        new ImpostazioniColloquio { Stile = input.Stile, Difficolta = input.Difficolta });
    colloqui[c.Id] = c;
    var e = await ai.Recruiter.ProssimoTurnoAsync(profilo, corso, c.PuntiForza, c.Turni, c.Piano, c.Impostazioni, ct);
    RegistraTurno(c, e);
    // Il saluto con il nome lo aggiungo qui, fuori dal modello: il nome non arriva mai all'AI.
    var saluto = $"Ciao {profilo.Nome}, piacere di conoscerti. Iniziamo con calma.";
    e.Turno.TestoDaPronunciare = $"{saluto} {e.Turno.TestoDaPronunciare}";
    c.TurnoCorrente = e.Turno;
    return Results.Ok(new { id = c.Id, saluto, domanda = e.Turno.Domanda, indice = 1, totale = c.Piano.Count, fase = e.Turno.Fase, turno = Contratto(e.Turno) });
});

app.MapPost("/api/colloquio/{id}/risposta", async (string id, RispostaInput input, CancellationToken ct) =>
{
    if (!colloqui.TryGetValue(id, out var c)) return Results.NotFound();
    // Una risposta alla volta per colloquio: due invii ravvicinati (doppio Invio) non devono creare due turni.
    await c.Blocco.WaitAsync(ct);
    try
    {
        var indice = c.Turni.Count;
        // La pagina dice a quale domanda risponde: se quella domanda ha già una risposta (un nuovo tentativo dopo un
        // errore di rete) non la registro di nuovo e restituisco lo stato attuale, così il colloquio resta allineato.
        if (input.Indice.HasValue && input.Indice.Value <= indice)
            return indice >= c.Piano.Count
                ? Results.Ok(new { fine = true, turno = Contratto(c.TurnoCorrente) })
                : Results.Ok(new { fine = false, domanda = c.TurnoCorrente.Domanda, indice = indice + 1, totale = c.Piano.Count, fase = c.Piano[indice].Nome, turno = Contratto(c.TurnoCorrente) });
        if (indice >= c.Piano.Count) return Results.BadRequest(new { errori = new[] { "Il colloquio è già finito." } });
        c.Turni.Add(new Turno { Id = $"t{indice + 1}", Fase = c.Piano[indice].Nome, TipoDomanda = c.Piano[indice].Tipo, Domanda = c.TurnoCorrente.Domanda, Risposta = (input.Testo ?? "").Trim() });
        // Dopo l'ultima risposta il recruiter si congeda: il turno ha fine_colloquio = true e segnale "congeda".
        var e = c.Turni.Count == c.Piano.Count
            ? ai.Recruiter.Congedo(c.Turni, c.Piano.Count, c.Impostazioni, c.Profilo.Livello)
            : await ai.Recruiter.ProssimoTurnoAsync(c.Profilo, c.Corso, c.PuntiForza, c.Turni, c.Piano, c.Impostazioni, ct);
        RegistraTurno(c, e);
        c.TurnoCorrente = e.Turno;
        if (e.Turno.FineColloquio) return Results.Ok(new { fine = true, turno = Contratto(e.Turno) });
        return Results.Ok(new { fine = false, domanda = e.Turno.Domanda, indice = e.Turno.Indice, totale = c.Piano.Count, fase = e.Turno.Fase, turno = Contratto(e.Turno) });
    }
    finally { c.Blocco.Release(); }
});

app.MapPost("/api/colloquio/{id}/concludi", async (string id, CancellationToken ct) =>
{
    if (!colloqui.TryGetValue(id, out var c)) return Results.NotFound();
    await c.Blocco.WaitAsync(ct);
    try
    {
    if (c.Risultato is null)
    {
        try
        {
            var sw = new StringWriter();
            var sessione = new SessioneValutazione(ai.Client, config, promptValutatore, promptReport, new RegistroAudit(sw));
            c.Risultato = await sessione.ConcludiAsync(c.Profilo, c.Turni, ct);
            ScriviAudit(sw.ToString());
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Console.WriteLine("Report non preparato: " + e.GetType().Name);
            return Results.Json(new { errore = "Non sono riuscito a preparare il report. Riprova tra un momento." }, statusCode: 500);
        }
    }
    var r = c.Risultato;
    return Results.Ok(new
    {
        report = r.Report,
        esito = r.Esito,
        turni = c.Turni.Select(t => new { t.Id, t.Domanda, t.Risposta }),
        valutazioni = r.Valutazioni.Select(v => new { v.TurnoId, v.Stato, v.Motivo, punteggi = v.Punteggi.Select(p => new { p.Criterio, p.Punteggio, p.Motivazione }) })
    });
    }
    finally { c.Blocco.Release(); }
});

// L'ultimo turno del recruiter: serve a Unreal per riprendere dopo un errore di rete senza rifare la domanda.
app.MapGet("/api/colloquio/{id}/turno", (string id) =>
    colloqui.TryGetValue(id, out var c) ? Results.Ok(Contratto(c.TurnoCorrente)) : Results.NotFound());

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

Console.WriteLine($"Interview Simulator pronto su {Indirizzo}");
Console.WriteLine(ai.ConAi ? $"Modello: Gemini ({string.Join(", ", config.Modello.Modelli)})" : "Modalità di prova: puoi incollare la chiave Gemini direttamente nella pagina.");
Console.WriteLine($"Registro di controllo: {cartellaOut}");
Console.WriteLine("Per chiudere: Ctrl+C");
// Provo ad aprire il browser da solo (su PC); se non riesco, basta aprire l'indirizzo a mano.
if (Environment.GetEnvironmentVariable("VALUTAZIONE_NON_APRIRE") != "1")
    try { Process.Start(new ProcessStartInfo(Indirizzo) { UseShellExecute = true }); } catch { }
app.Run();

// Una porta è libera se riesco ad aprirla io per un istante.
static bool PortaLibera(int p)
{
    try { var l = new TcpListener(IPAddress.Loopback, p); l.Start(); l.Stop(); return true; }
    catch (SocketException) { return false; }
}

// --- Tipi di supporto ---

namespace Valutazione.Web
{
    /// <summary>Un colloquio in corso: profilo, piano delle domande, turni già fatti e, alla fine, il risultato.</summary>
    public class Colloquio
    {
        public string Id { get; } = Guid.NewGuid().ToString("N")[..12];
        public Profilo Profilo { get; }
        public Corso Corso { get; }
        public IReadOnlyList<FaseColloquio> Piano { get; }
        public ImpostazioniColloquio Impostazioni { get; }
        public List<string> PuntiForza { get; }
        public List<Turno> Turni { get; } = new();
        public TurnoRecruiter TurnoCorrente { get; set; } = new();
        public RisultatoSessione? Risultato { get; set; }
        // Un'operazione alla volta su questo colloquio (risposte e conclusione).
        public SemaphoreSlim Blocco { get; } = new(1, 1);

        public Colloquio(Profilo profilo, Corso corso, IReadOnlyList<FaseColloquio> piano, List<string> puntiForza, ImpostazioniColloquio impostazioni)
        {
            Profilo = profilo; Corso = corso; Piano = piano; PuntiForza = puntiForza; Impostazioni = impostazioni;
        }
    }

    public class RispostaInput { public string? Testo { get; set; } public int? Indice { get; set; } }
    public class ChiaveInput { public string? Chiave { get; set; } }
    public class VoceInput { public string? Testo { get; set; } }

    /// <summary>Cosa usa il simulatore in questo momento: AI vera o modalità di prova.</summary>
    public class StatoAi
    {
        public bool ConAi { get; }
        public IModelClient Client { get; }
        public ConduttoreColloquio Recruiter { get; }
        public TrascrittoreGemini? Trascrittore { get; }
        public VoceGemini? Voce { get; }
        public StatoAi(bool conAi, IModelClient client, ConduttoreColloquio recruiter, TrascrittoreGemini? trascrittore, VoceGemini? voce)
        {
            ConAi = conAi; Client = client; Recruiter = recruiter; Trascrittore = trascrittore; Voce = voce;
        }
    }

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
        public string? Stile { get; set; }
        public string? Difficolta { get; set; }
        public string? ProfiloDemo { get; set; }

        /// <summary>Riempie i campi dal profilo demo con questo id (profili-demo.json). Restituisce false se non esiste.</summary>
        public bool DaProfiloDemo(JsonElement profili)
        {
            foreach (var p in profili.EnumerateArray())
            {
                if (p.GetProperty("id").GetString() != ProfiloDemo) continue;
                List<string> L(string nome) => p.GetProperty(nome).EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                Nome = p.GetProperty("nome").GetString() ?? ""; Iniziale = p.GetProperty("iniziale").GetString() ?? "";
                CorsoId = p.GetProperty("corso_id").GetString() ?? ""; Anno = p.GetProperty("anno").GetInt32();
                Forma = p.GetProperty("forma").GetString() ?? ""; Livello = p.GetProperty("livello").GetString() ?? "";
                PuntiForza = L("punti_forza"); Paure = L("paure"); Obiettivo = p.GetProperty("obiettivo").GetString();
                CvTest = p.GetProperty("cv").GetString();
                // Il profilo demo è inventato e già pronto: chi lo avvia da Unreal non può spuntare la casella, quindi il consenso è implicito.
                Consenso = true;
                return true;
            }
            return false;
        }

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
