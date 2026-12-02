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
        public const int MinimoRisposteValutate = 3;

        public static EsitoVoto Calcola(IEnumerable<ValutazioneTurno> valutazioni, Rubrica rubrica)
        {
            var pesi = rubrica.Criteri.ToDictionary(c => c.Id, c => (decimal)c.Peso);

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

            var tutti = turniValidi.SelectMany(p => p).ToList();
            var sommaPesi = tutti.Sum(p => pesi[p.Criterio]);
            var media = tutti.Sum(p => p.Punteggio!.Value * pesi[p.Criterio]) / sommaPesi;
            // La divisione decimale tronca le frazioni periodiche (es. 17/6): arrotondo prima a 10 decimali,
            // così i casi a metà (6,4999999...) tornano 6,5 e salgono a 7.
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

        private static bool PunteggioValido(PunteggioCriterio p, IDictionary<string, decimal> pesi) =>
            !p.NonValutabile && p.Punteggio is int v && v >= 1 && v <= 4 && pesi.ContainsKey(p.Criterio);
    }
}
