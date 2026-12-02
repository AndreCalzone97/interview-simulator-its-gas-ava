// ModelloDemo.cs
// In questo file preparo un modello finto per la demo senza chiave: legge la risposta dello studente dal messaggio
// e restituisce una valutazione semplice ma nel formato giusto, citando una frase vera come prova.
// Per il report risponde con un testo non valido, così si vede anche il report di riserva costruito dal programma.
// Serve a mostrare tutto il percorso anche senza internet; i giudizi veri li dà Gemini con --reale.

using System.Text.RegularExpressions;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;

namespace Valutazione.Demo;

public class ModelloDemo : IModelClient
{
    public string NomeModello => "demo-senza-chiave";

    public Task<string> InviaAsync(RichiestaModello richiesta, CancellationToken ct = default)
    {
        if (!richiesta.Sistema.Contains("valutatore", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult("{}");

        // Prendo la risposta tra i tag e uso le prime 6 parole come prova: sono parole vere dello studente.
        var m = Regex.Match(richiesta.Messaggio, @"<risposta_candidato\w*>\s*(.*?)\s*</risposta_candidato\w*>", RegexOptions.Singleline);
        var parole = m.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var prova = string.Join(" ", parole.Take(6)).TrimEnd('.', ',');
        // Il punteggio dipende solo dalla lunghezza: è una regola da demo, non una valutazione.
        var punteggio = parole.Length > 50 ? 4 : parole.Length > 15 ? 3 : 2;

        var criteri = Regex.Matches(richiesta.Messaggio, @"^- ([a-z_]+) \(", RegexOptions.Multiline).Select(x => x.Groups[1].Value).Distinct().ToList();
        if (criteri.Count == 0) criteri = new List<string> { "chiarezza_struttura", "pertinenza" };
        var json = new JObject
        {
            ["criteri"] = new JArray(criteri.Select(c => new JObject
            {
                ["criterio"] = c, ["punteggio"] = punteggio, ["evidenza"] = prova,
                ["motivazione"] = Commento(c, punteggio)
            }))
        };
        return Task.FromResult(json.ToString());
    }

    // Commenti di esempio diversi per criterio, così il report di prova si legge meglio. Non giudicano davvero la risposta.
    private static string Commento(string criterio, int punteggio) => (criterio, punteggio >= 3) switch
    {
        ("chiarezza_struttura", true) => "(prova) La risposta segue un ordine chiaro.",
        ("chiarezza_struttura", false) => "(prova) Prova a dare un ordine: situazione, cosa hai fatto, risultato.",
        ("pertinenza", true) => "(prova) Rispondi alla domanda senza divagare.",
        ("pertinenza", false) => "(prova) Collega di più la risposta a quello che ti è stato chiesto.",
        ("motivazione_interesse", true) => "(prova) Si capisce perché ti interessa questo ruolo.",
        ("motivazione_interesse", false) => "(prova) Racconta cosa ti attira davvero di questo lavoro.",
        ("consapevolezza_se", true) => "(prova) Parli di te con esempi concreti.",
        ("consapevolezza_se", false) => "(prova) Aggiungi un esempio che mostri come sei.",
        ("ragionamento_tecnico", true) => "(prova) Spieghi i passaggi tecnici che hai seguito.",
        (_, _) => "(prova) Aggiungi un dettaglio concreto su cosa hai fatto tu."
    };
}
