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
        var punteggio = parole.Length > 50 ? 3 : 2;

        var criteri = Regex.Matches(richiesta.Messaggio, @"^- ([a-z_]+) \(", RegexOptions.Multiline).Select(x => x.Groups[1].Value).Distinct().ToList();
        if (criteri.Count == 0) criteri = new List<string> { "chiarezza_struttura", "pertinenza" };
        var json = new JObject
        {
            ["criteri"] = new JArray(criteri.Select(c => new JObject
            {
                ["criterio"] = c, ["punteggio"] = punteggio, ["evidenza"] = prova,
                ["motivazione"] = "Valutazione di prova della demo senza chiave."
            }))
        };
        return Task.FromResult(json.ToString());
    }
}
