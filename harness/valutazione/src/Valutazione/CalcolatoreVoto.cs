// CalcolatoreVoto.cs
// In questo file trasformo i punteggi dei criteri (da 1 a 4) in un voto da 1 a 10 e in un livello.
// Ho deciso che il voto lo calcoli sempre il codice e mai il modello AI: così è ripetibile, spiegabile e non si può "convincere" l'AI a dare 10.

using System;
using System.Collections.Generic;
using System.Linq;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    /// <summary>
    /// Trasforma i punteggi validi in voto (1-10) e livello. Il voto lo decide sempre il codice, mai il modello.
    /// </summary>
    public static class CalcolatoreVoto
    {
        // Sotto le 3 risposte valutate non do un voto: sarebbe poco affidabile e potrebbe scoraggiare lo studente.
        public const int MinimoRisposteValutate = 3;

        public static EsitoVoto Calcola(IEnumerable<ValutazioneTurno> valutazioni, Rubrica rubrica)
        {
            // Preparo una tabella criterio -> peso. Uso "decimal" invece di "double" perché fa i conti con i decimali in modo esatto.
            var pesi = rubrica.Criteri.ToDictionary(c => c.Id, c => (decimal)c.Peso);

            // Tengo solo i turni valutati e, dentro ognuno, solo i punteggi validi.
            // Scarto i turni rimasti senza punteggi validi: non devono contare come "risposta valutata".
            var turniValidi = valutazioni
                .Where(v => v.Stato == StatoValutazione.Valutato)
                .Select(v => v.Punteggi.Where(p => PunteggioValido(p, pesi)).ToList())
                .Where(punteggi => punteggi.Count > 0)
                .ToList();

            var esito = new EsitoVoto { RisposteValutate = turniValidi.Count };
            if (turniValidi.Count < MinimoRisposteValutate)
            {
                esito.Parziale = true;
                return esito;
            }

            // Media ponderata: ogni punteggio conta quanto il peso del suo criterio (oggi tutti i pesi valgono 1).
            var tutti = turniValidi.SelectMany(p => p).ToList();
            var sommaPesi = tutti.Sum(p => pesi[p.Criterio]);
            var media = tutti.Sum(p => p.Punteggio!.Value * pesi[p.Criterio]) / sommaPesi;

            // Porto la media da 1-4 a 1-10. La divisione decimale tronca le frazioni periodiche (es. 17/6),
            // quindi arrotondo prima a 10 decimali: così 6,4999999... torna 6,5 e, con l'arrotondamento "a metà verso l'alto", diventa 7.
            var grezzo = Math.Round(1m + (media - 1m) * 3m, 10);
            var voto = (int)Math.Round(grezzo, MidpointRounding.AwayFromZero);

            esito.Media = (double)Math.Round(media, 4);
            esito.Voto = voto;
            esito.Livello = LivelloPer(voto);
            return esito;
        }

        /// <summary>8-10 pronto, 6-7 quasi pronto, 1-5 da preparare (soglie decise dal team il 2 dicembre 2026).</summary>
        public static string LivelloPer(int voto) =>
            voto >= 8 ? "pronto" : voto >= 6 ? "quasi pronto" : "da preparare";

        // Un punteggio è valido solo se non è "non valutabile", sta tra 1 e 4 e appartiene a un criterio della griglia.
        private static bool PunteggioValido(PunteggioCriterio p, IDictionary<string, decimal> pesi) =>
            !p.NonValutabile && p.Punteggio is int v && v >= 1 && v <= 4 && pesi.ContainsKey(p.Criterio);

        // Stessa regola, usata anche dal report di riserva: così voto e report contano gli stessi punteggi.
        internal static bool PunteggioValido(PunteggioCriterio p, Rubrica rubrica) =>
            !p.NonValutabile && p.Punteggio is int v && v >= 1 && v <= 4 && rubrica.Criteri.Any(c => c.Id == p.Criterio);
    }
}
