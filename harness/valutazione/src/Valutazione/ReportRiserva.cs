// ReportRiserva.cs
// In questo file costruisco un report usando solo i dati, senza il modello AI.
// Lo uso quando il modello non risponde bene due volte o quando non ci sono risposte valutate:
// lo studente riceve comunque un feedback corretto, anche se meno ricco.

using System.Collections.Generic;
using System.Linq;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class ReportRiserva
    {
        public static Report Costruisci(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, EsitoVoto esito, Rubrica rubrica)
        {
            var criteri = rubrica.Criteri.ToDictionary(c => c.Id);

            // Raccolgo tutti i punteggi validi con il turno a cui appartengono.
            var punteggi = valutazioni
                .Where(v => v.Stato == StatoValutazione.Valutato)
                .SelectMany(v => v.Punteggi
                    .Where(p => p.Punteggio is int && criteri.ContainsKey(p.Criterio))
                    .Select(p => (Turno: v.TurnoId, P: p)))
                .ToList();

            var quanti = esito.Parziale ? 1 : 3;

            // Punti di forza: i punteggi più alti. Uso un ordinamento stabile, così a parità vince il turno che viene prima.
            var forze = punteggi.OrderByDescending(x => x.P.Punteggio).Take(quanti)
                .Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = $"{criteri[x.P.Criterio].Nome}: {x.P.Motivazione}".Trim(),
                    Consiglio = "Continua così: è un punto su cui puoi contare."
                }).ToList();

            // Passi per migliorare: i punteggi più bassi, con il consiglio preso dal livello successivo della griglia.
            var passi = punteggi.OrderBy(x => x.P.Punteggio).Take(quanti)
                .Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = $"{criteri[x.P.Criterio].Nome}: {x.P.Motivazione}".Trim(),
                    Consiglio = ConsiglioPerSalire(criteri[x.P.Criterio], x.P.Punteggio!.Value)
                }).ToList();

            return new Report
            {
                Voto = esito.Voto,
                Livello = esito.Livello,
                FraseVoto = esito.Voto is int v
                    ? $"Voto {v}/10, livello {esito.Livello}. È un punto di partenza: qui sotto trovi cosa funziona già e i passi per migliorare."
                    : "Colloquio troppo breve per un voto: servono almeno 3 risposte valutate. Riprova quando vuoi.",
                PuntiForza = forze,
                Miglioramenti = passi,
                ProssimiPassi = { "Rileggi le tue risposte nel riepilogo e prova a rispondere di nuovo alle domande più difficili." },
                Parziale = esito.Parziale,
                DiRiserva = true
            };
        }

        // Il consiglio per salire è la descrizione del livello successivo: dice concretamente come appare una risposta migliore.
        private static string ConsiglioPerSalire(Criterio c, int punteggio) =>
            punteggio >= 4 ? "Mantieni questo livello."
                : c.Descrittori.TryGetValue(punteggio + 1, out var prossimo) ? $"Per salire: {prossimo}" : "Prova ad aggiungere un esempio concreto.";
    }
}
