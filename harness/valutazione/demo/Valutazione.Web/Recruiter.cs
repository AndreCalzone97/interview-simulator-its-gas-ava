// Recruiter.cs
// In questo file preparo le domande del recruiter per il simulatore web. È una versione di partenza, pensata per essere
// sostituita dalla parte conversazione (ruoli A e B) senza toccare la valutazione. Qui uso un piano fisso di fasi (accoglienza, motivazione, tecnica, approfondimento,
// su di sé, chiusura) e chiedo a Gemini di scrivere la domanda adatta al profilo; senza AI uso domande già scritte.
// Ho tenuto il piano nel codice perché è semplice da leggere e da sostituire quando arriva il lavoro dei colleghi.

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using System.Text;

namespace Valutazione.Web;

public record Fase(string Nome, string Tipo, string Scopo);

public class Recruiter
{
    // Le sei fasi del colloquio completo; con 4 o 5 domande ne tolgo alcune (vedi Piano).
    private static readonly Fase[] Tutte =
    {
        new("accoglienza", "su_di_se", "fai presentare la persona: chi è e che percorso ha fatto"),
        new("motivazionale", "motivazionale", "chiedi perché ha scelto questo corso e questa posizione"),
        new("tecnica", "tecnica", "chiedi di raccontare un progetto o un'attività tecnica concreta del corso o del CV"),
        new("approfondimento", "tecnica", "approfondisci un dettaglio della risposta tecnica precedente: scelte fatte, problemi, risultati"),
        new("su_di_se", "su_di_se", "chiedi un punto debole o una difficoltà superata e cosa ha imparato"),
        new("chiusura", "motivazionale", "chiedi quali obiettivi ha per i prossimi anni e cosa cerca in un'azienda")
    };

    // Termini tecnici tipici di ogni famiglia di corsi: aiutano la trascrizione a scriverli giusti (es. "RAG", non "LLM").
    public static readonly IReadOnlyDictionary<string, string[]> Glossario = new Dictionary<string, string[]>
    {
        ["dati_ai"] = new[] { "RAG", "LLM", "prompt", "dataset", "machine learning", "deep learning", "Python", "pandas", "Power BI", "SQL", "embedding", "fine-tuning", "accuracy", "recall", "dashboard" },
        ["sviluppo"] = new[] { "frontend", "backend", "full stack", "JavaScript", "TypeScript", "React", "Node.js", "API", "REST", "database", "Git", "GitHub", "deploy", "framework", "debug" },
        ["cloud_cyber"] = new[] { "cloud", "AWS", "Azure", "Docker", "Kubernetes", "Linux", "firewall", "SIEM", "SOC", "phishing", "malware", "Nmap", "Wireshark", "Terraform", "deploy" },
        ["digitale_3d"] = new[] { "Unity", "Blender", "low poly", "rendering", "texture", "shader", "VR", "AR", "digital twin", "SEO", "Google Analytics", "Canva", "storyboard", "motion" }
    };

    public static IReadOnlyList<Fase> Piano(int domande) => domande switch
    {
        <= 4 => new[] { Tutte[0], Tutte[1], Tutte[2], Tutte[4] },
        5 => new[] { Tutte[0], Tutte[1], Tutte[2], Tutte[3], Tutte[4] },
        _ => Tutte
    };

    // Domande di riserva, usate senza AI o se il modello non risponde: generiche ma sensate per ogni corso.
    private static readonly Dictionary<string, string> Riserva = new()
    {
        ["accoglienza"] = "Per iniziare, parlami un po' di te e del percorso che ti ha portato all'ITS.",
        ["motivazionale"] = "Perché hai scelto il corso {corso} e cosa ti attira del ruolo di {posizione}?",
        ["tecnica"] = "Raccontami un progetto o un esercizio del corso di cui vai fiero o fiera: cosa hai fatto tu, in concreto?",
        ["approfondimento"] = "In quel progetto, qual è stata la difficoltà più grande e come l'hai risolta?",
        ["su_di_se"] = "Qual è un aspetto su cui stai ancora lavorando, e come lo stai migliorando?",
        ["chiusura"] = "Dove ti vedi tra un paio d'anni, e cosa cerchi in un'azienda per crescere?"
    };

    private readonly IModelClient? _client;
    private readonly string _prompt;

    public Recruiter(IModelClient? client, string prompt)
    {
        _client = client;
        _prompt = prompt;
    }

    public async Task<string> ProssimaAsync(Profilo p, Corso corso, IReadOnlyList<string> puntiForza, IReadOnlyList<Turno> storia, Fase fase, CancellationToken ct = default)
    {
        var riserva = Riserva[fase.Nome].Replace("{corso}", corso.Nome).Replace("{posizione}", corso.Posizione);
        if (_client is null) return riserva;

        try
        {
            var testo = await _client.InviaAsync(new RichiestaModello { Sistema = _prompt, Messaggio = Messaggio(p, corso, puntiForza, storia, fase), MaxToken = 800 }, ct);
            var domanda = (string?)EstrattoreJson.PrimoOggetto(testo)?["domanda"];
            // Tengo la domanda solo se ha una lunghezza ragionevole e finisce come una frase completa (?, . o !):
            // una domanda tagliata a metà ("così iniziamo a conoscer") metterebbe a disagio lo studente.
            domanda = domanda?.Trim();
            // Il saluto lo fa la pagina con il nome: se il modello apre con "Benvenuto!" o "Ciao", lo tolgo.
            if (domanda != null) domanda = SenzaSaluto(domanda);
            if (!string.IsNullOrWhiteSpace(domanda) && domanda!.Length is > 10 and < 500 && "?.!".IndexOf(domanda[domanda.Length - 1]) >= 0)
                return TestoSicuro.Neutralizza(domanda);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception) { /* modello non disponibile o risposta strana: vado avanti con la domanda di riserva */ }
        return riserva;
    }

    private static readonly System.Text.RegularExpressions.Regex Saluto = new(@"^\s*(benvenut[oaei]|ciao|salve|buongiorno|buonasera)\b[^.!?]{0,40}[.!,]\s*", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    internal static string SenzaSaluto(string domanda)
    {
        var d = Saluto.Replace(domanda, "").Trim();
        return d.Length > 10 ? char.ToUpperInvariant(d[0]) + d[1..] : domanda;
    }

    // Il messaggio contiene il profilo SENZA nome e iniziale, e le risposte precedenti dentro il recinto.
    private static string Messaggio(Profilo p, Corso corso, IReadOnlyList<string> puntiForza, IReadOnlyList<Turno> storia, Fase fase)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Fase: {fase.Nome} (tipo di domanda: {fase.Tipo}). Scopo: {fase.Scopo}.");
        sb.AppendLine($"Corso ITS: {corso.Nome}. Posizione del colloquio: {corso.Posizione}. Anno di corso: {(p.Anno?.ToString() ?? "non indicato")}. Livello percepito: {p.Livello}. Forma grammaticale: {p.Forma}.");
        if (puntiForza.Count > 0) sb.AppendLine($"Punti di forza indicati: {string.Join(", ", puntiForza)}.");
        if (p.Paure.Count > 0) sb.AppendLine($"Paure indicate: {string.Join(", ", p.Paure)}.");
        if (p.Obiettivo != null) sb.AppendLine($"Obiettivo del colloquio: {p.Obiettivo}.");
        if (p.Cv != null)
            sb.AppendLine(TestoSicuro.Racchiudi("testo_studente",
                $"CV - competenze: {string.Join("; ", p.Cv.Competenze)}\nprogetti: {string.Join("; ", p.Cv.Progetti)}\nesperienze: {string.Join("; ", p.Cv.Esperienze)}\nformazione: {string.Join("; ", p.Cv.Formazione)}"));
        // Passo tutte le risposte già date (al massimo 6, accorciate): così il recruiter sa cosa lo studente ha già
        // raccontato e non lo richiede. L'ultima la lascio più lunga perché è quella a cui collegarsi.
        // Sono poche centinaia di parole in più: con un modello "lite" il tempo di risposta cambia di poco.
        var ultime = storia.TakeLast(6).ToList();
        for (int i = 0; i < ultime.Count; i++)
        {
            var max = i == ultime.Count - 1 ? 700 : 350;
            var r = ultime[i].Risposta;
            sb.AppendLine($"Domanda fatta: {TestoSicuro.Neutralizza(ultime[i].Domanda)}");
            sb.AppendLine(TestoSicuro.Racchiudi("testo_studente", r.Length > max ? r[..max] : r));
        }
        if (storia.Count > 0)
            sb.AppendLine("Non ripetere le domande già fatte e non chiedere informazioni che lo studente ha già dato nelle risposte qui sopra; se puoi, approfondisci un dettaglio concreto dell'ultima risposta.");
        return sb.ToString();
    }
}
