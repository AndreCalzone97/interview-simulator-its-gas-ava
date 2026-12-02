// ControlliReport.cs
// In questo file controllo che il report scritto dal modello rispetti le regole prima di mostrarlo allo studente.
// Restituisco una lista di problemi: se è vuota il report va bene, altrimenti il generatore riprova o usa il report di riserva.

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class ControlliReport
    {
        // Limito la lunghezza: un report troppo lungo non viene letto, soprattutto da uno studente agitato dopo il colloquio.
        public const int LunghezzaMassima = 3000;

        // Riconosco sia "7/10" sia "7 su 10"; il (?<!\d) evita di leggere "110/10" come 10.
        private static readonly Regex VotoNelTesto = new Regex(@"(?<!\d)(\d{1,2})\s*(?:/|su)\s*10\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Per il livello cerco solo le forme esplicite: "livello X" oppure "quasi pronto/a". Non cerco "pronto" da solo,
        // perché frasi come "non sei ancora pronto" o "sei pronta a migliorare" non indicano un livello.
        private static readonly Regex LivelloEsplicito = new Regex(@"livello\s*[:""]?\s*(quasi\s+pront[oaie]|da\s+preparare|pront[oaie])\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex QuasiPronto = new Regex(@"\bquasi\s+pront[oaie]\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static List<string> Verifica(Report r, IReadOnlyList<Turno> turni, EsitoVoto esito)
        {
            var errori = new List<string>();

            // Quanti punti servono: 3 e 3 di norma; con un report parziale ne basta 1 e 1 (se c'è almeno una risposta valutata).
            var minimo = esito.Parziale ? (esito.RisposteValutate > 0 ? 1 : 0) : 3;
            if (r.PuntiForza.Count < minimo) errori.Add($"Servono almeno {minimo} punti di forza, ce ne sono {r.PuntiForza.Count}.");
            if (r.Miglioramenti.Count < minimo) errori.Add($"Servono almeno {minimo} passi per migliorare, ce ne sono {r.Miglioramenti.Count}.");

            // Ogni punto deve riferirsi a una risposta che esiste davvero: niente frasi generiche o turni inventati.
            var ids = new HashSet<string>(turni.Select(t => t.Id));
            foreach (var p in r.PuntiForza.Concat(r.Miglioramenti))
                if (!ids.Contains(p.TurnoId)) errori.Add($"Il punto cita il turno {p.TurnoId}, che non esiste.");

            // Il voto scritto nel testo (es. "7/10" o "7 su 10") deve essere quello calcolato dal codice.
            var testi = TuttiITesti(r).ToList();
            foreach (Match m in VotoNelTesto.Matches(string.Join("\n", testi)))
                if (esito.Voto is null || int.Parse(m.Groups[1].Value) != esito.Voto)
                    errori.Add($"Il testo dice {m.Value}, ma il voto calcolato è {(esito.Voto?.ToString() ?? "assente")}.");

            // Nella frase del voto il livello nominato deve essere quello calcolato.
            foreach (var livello in LivelliCitati(r.FraseVoto))
                if (livello != esito.Livello)
                    errori.Add($"La frase del voto parla di livello \"{livello}\", ma il livello calcolato è \"{esito.Livello ?? "assente"}\".");

            if (testi.Sum(t => t.Length) > LunghezzaMassima)
                errori.Add($"Il report è troppo lungo (oltre {LunghezzaMassima} caratteri).");

            return errori;
        }

        private static IEnumerable<string> TuttiITesti(Report r)
        {
            yield return r.FraseVoto;
            yield return r.CollegamentoObiettivo;
            foreach (var g in r.GiudiziCriteri) yield return g.Giudizio;
            foreach (var p in r.PuntiForza.Concat(r.Miglioramenti)) { yield return p.Testo; yield return p.Consiglio; }
            foreach (var s in r.ProssimiPassi) yield return s;
        }

        // Riporto ogni forma trovata al nome ufficiale del livello ("quasi pronta" -> "quasi pronto").
        private static IEnumerable<string> LivelliCitati(string frase)
        {
            var trovati = new HashSet<string>();
            if (QuasiPronto.IsMatch(frase)) trovati.Add("quasi pronto");
            foreach (Match m in LivelloEsplicito.Matches(frase))
            {
                var t = m.Groups[1].Value.ToLowerInvariant();
                trovati.Add(t.StartsWith("quasi") ? "quasi pronto" : t.StartsWith("da") ? "da preparare" : "pronto");
            }
            return trovati;
        }
    }
}
