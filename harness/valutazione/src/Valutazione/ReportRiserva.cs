// ReportRiserva.cs
// In questo file costruisco un report usando solo i dati, senza il modello AI.
// Lo uso quando il modello non risponde bene due volte o quando non ci sono risposte valutate:
// lo studente riceve comunque un feedback corretto, anche se meno ricco. Deve sempre superare ControlliReport.

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class ReportRiserva
    {
        // Limito ogni testo per restare sotto la lunghezza massima del report anche con motivazioni molto lunghe.
        private const int MaxTesto = 200;
        private static readonly Regex VotiNelTesto = new Regex(@"\d+\s*(?:/|su)\s*10\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static Report Costruisci(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, EsitoVoto esito, Rubrica rubrica)
        {
            var criteri = rubrica.Criteri.ToDictionary(c => c.Id);
            var turniEsistenti = new HashSet<string>(turni.Select(t => t.Id));

            // Raccolgo solo i punteggi validi (stessa regola del calcolo del voto) di turni che esistono davvero.
            var punteggi = valutazioni
                .Where(v => v.Stato == StatoValutazione.Valutato && turniEsistenti.Contains(v.TurnoId))
                .SelectMany(v => v.Punteggi.Where(p => CalcolatoreVoto.PunteggioValido(p, rubrica)).Select(p => (Turno: v.TurnoId, P: p)))
                .ToList();

            var quanti = esito.Parziale ? 1 : 3;

            // Punti di forza: i punteggi più alti. L'ordinamento è stabile, così a parità vince il turno che viene prima.
            var forze = punteggi.OrderByDescending(x => x.P.Punteggio).Take(quanti).ToList();

            // Passi per migliorare: i punteggi più bassi. Se posso, evito di ripetere un punto già usato tra i punti di forza.
            var restanti = punteggi.Except(forze).ToList();
            var passi = (restanti.Count >= quanti ? restanti : punteggi).OrderBy(x => x.P.Punteggio).Take(quanti).ToList();

            return new Report
            {
                Voto = esito.Voto,
                Livello = esito.Livello,
                FraseVoto = esito.Voto is int v
                    ? $"Ho ascoltato le tue risposte: il voto è {v}/10, livello {esito.Livello}. Qui sotto ti dico cosa funziona già e i passi che ti consiglio per migliorare."
                    : "Il colloquio è stato troppo breve per darti un voto: mi servono almeno 3 risposte valutate. Riprova quando vuoi, ti aspetto.",
                PuntiForza = forze.Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = Testo(criteri[x.P.Criterio], x.P),
                    // Con un punteggio basso non scrivo "continua così": sarebbe in contraddizione con i dati.
                    Consiglio = x.P.Punteggio >= 3 ? "Ho apprezzato questo punto: continua così, è un punto su cui puoi contare." : "Parti da qui: è la base su cui costruire."
                }).ToList(),
                Miglioramenti = passi.Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = Testo(criteri[x.P.Criterio], x.P),
                    Consiglio = ConsiglioPerSalire(criteri[x.P.Criterio], x.P.Punteggio!.Value)
                }).ToList(),
                ProssimiPassi = { "Ti consiglio di rileggere le tue risposte nel riepilogo e di riprovare le domande più difficili." },
                Parziale = esito.Parziale,
                DiRiserva = true
            };
        }

        // Il testo di un punto: nome del criterio e motivazione, senza eventuali voti scritti dal modello e accorciato.
        private static string Testo(Criterio c, PunteggioCriterio p) =>
            Accorcia($"{c.Nome}: {VotiNelTesto.Replace(p.Motivazione, "").Trim()}".Trim().TrimEnd(':'));

        // Il consiglio per salire è la descrizione del livello successivo: dice concretamente come appare una risposta migliore.
        // Al livello massimo do comunque un passo pratico, perché questa è la sezione "passi per migliorare".
        private static string ConsiglioPerSalire(Criterio c, int punteggio) =>
            Accorcia(punteggio >= 4 ? "Prova ad aggiungere un risultato concreto o un numero che lo dimostri."
                : c.Descrittori.TryGetValue(punteggio + 1, out var prossimo) ? $"Per salire: {prossimo}" : "Prova ad aggiungere un esempio concreto.");

        private static string Accorcia(string s) => s.Length <= MaxTesto ? s : s.Substring(0, MaxTesto - 1) + "…";
    }
}
