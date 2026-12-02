// Riepilogo.cs
// In questo file trasformo report e risposte in un testo semplice da leggere e da scaricare.
// Lo tengo breve: in alto voto e punti principali, poi ogni domanda con la risposta e un commento.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class Riepilogo
    {
        public static string ComeTesto(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, Report report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Interview Simulator — Riepilogo del colloquio");
            sb.AppendLine();
            sb.AppendLine(report.Voto is int v
                ? $"Voto: {v}/10 ({report.Livello})"
                : "Colloquio troppo breve per un voto (servono almeno 3 risposte valutate).");
            if (report.FraseVoto.Length > 0) sb.AppendLine(report.FraseVoto);

            // Elenco prima i punti di forza e poi i passi per migliorare: parto da ciò che funziona, come abbiamo deciso.
            Sezione(sb, "Punti di forza", report.PuntiForza);
            Sezione(sb, "Passi per migliorare", report.Miglioramenti);

            sb.AppendLine();
            sb.AppendLine("Domande e risposte");
            var n = 0;
            foreach (var t in turni)
            {
                n++;
                var val = valutazioni.FirstOrDefault(x => x.TurnoId == t.Id);
                sb.AppendLine();
                sb.AppendLine($"{n}. Domanda: {t.Domanda}");
                sb.AppendLine($"   Risposta: {t.Risposta}");
                sb.AppendLine($"   Commento: {Commento(val)}");
            }
            return sb.ToString();
        }

        private static void Sezione(StringBuilder sb, string titolo, List<PuntoReport> punti)
        {
            if (punti.Count == 0) return;
            sb.AppendLine();
            sb.AppendLine(titolo);
            foreach (var p in punti)
                sb.AppendLine($"- {p.Testo}" + (p.Consiglio.Length > 0 ? $" ({p.Consiglio})" : ""));
        }

        // Il commento di un turno sono le motivazioni dei punteggi validi; se il turno non è stato valutato, dico perché.
        private static string Commento(ValutazioneTurno? val)
        {
            if (val is null) return "non valutata.";
            if (val.Stato != StatoValutazione.Valutato) return $"non valutata: {val.Motivo}";
            var motivi = val.Punteggi.Where(p => p.Punteggio is int && p.Motivazione.Length > 0).Select(p => p.Motivazione).ToList();
            return motivi.Count > 0 ? string.Join(" ", motivi) : "nessun commento disponibile.";
        }
    }
}
