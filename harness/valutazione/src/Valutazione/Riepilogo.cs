// Riepilogo.cs
// In questo file trasformo report e risposte nel riepilogo da leggere e scaricare.
// Prima costruisco un elenco di "blocchi" (titolo, sezione, punto, domanda...) e poi lo scrivo nei vari formati:
// testo semplice qui, Word in EsportaDocx e PDF in EsportaPdf. Così il contenuto è uno solo e i formati non si contraddicono.
// Lo tengo breve: in alto voto e punti principali, poi ogni domanda con la risposta e un commento.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public enum TipoBlocco { Titolo, Voto, Paragrafo, Sezione, Punto, Domanda, Risposta, Commento }

    /// <summary>Un pezzo del riepilogo: il tipo decide come lo scrive ogni formato.</summary>
    public class Blocco
    {
        public TipoBlocco Tipo { get; set; }
        public string Testo { get; set; } = "";
        public Blocco(TipoBlocco tipo, string testo) { Tipo = tipo; Testo = testo; }
    }

    public static class Riepilogo
    {
        public const string Titolo = "Interview Simulator — Riepilogo del colloquio";

        public static List<Blocco> Blocchi(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, Report report)
        {
            var b = new List<Blocco> { new Blocco(TipoBlocco.Titolo, Titolo) };
            b.Add(new Blocco(TipoBlocco.Voto, report.Voto is int v
                ? $"Voto: {v}/10 ({report.Livello})"
                : "Colloquio troppo breve per un voto (servono almeno 3 risposte valutate)."));
            if (report.Sintesi.Length > 0) b.Add(new Blocco(TipoBlocco.Paragrafo, "In sintesi: " + report.Sintesi));
            if (report.FraseVoto.Length > 0) b.Add(new Blocco(TipoBlocco.Paragrafo, report.FraseVoto));

            // Elenco prima i punti di forza e poi i passi per migliorare: parto da ciò che funziona, come abbiamo deciso.
            Sezione(b, "Punti di forza", report.PuntiForza);
            Sezione(b, "Passi per migliorare", report.Miglioramenti);

            if (report.Incoraggiamento.Length > 0) b.Add(new Blocco(TipoBlocco.Paragrafo, report.Incoraggiamento));

            b.Add(new Blocco(TipoBlocco.Sezione, "Domande e risposte"));
            var n = 0;
            foreach (var t in turni)
            {
                n++;
                b.Add(new Blocco(TipoBlocco.Domanda, $"{n}. Domanda: {t.Domanda}"));
                b.Add(new Blocco(TipoBlocco.Risposta, $"Risposta: {t.Risposta}"));
                b.Add(new Blocco(TipoBlocco.Commento, $"Commento: {Commento(valutazioni.FirstOrDefault(x => x.TurnoId == t.Id))}"));
            }
            return b;
        }

        public static string ComeTesto(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, Report report)
        {
            var sb = new StringBuilder();
            // Uso uno switch sul tipo di blocco: ogni tipo ha il suo modo di andare a capo e di rientrare.
            foreach (var blocco in Blocchi(turni, valutazioni, report))
            {
                switch (blocco.Tipo)
                {
                    case TipoBlocco.Titolo: sb.AppendLine(blocco.Testo); sb.AppendLine(); break;
                    case TipoBlocco.Sezione: sb.AppendLine(); sb.AppendLine(blocco.Testo); break;
                    case TipoBlocco.Punto: sb.AppendLine("- " + blocco.Testo); break;
                    case TipoBlocco.Domanda: sb.AppendLine(); sb.AppendLine(blocco.Testo); break;
                    case TipoBlocco.Risposta:
                    case TipoBlocco.Commento: sb.AppendLine("   " + blocco.Testo); break;
                    default: sb.AppendLine(blocco.Testo); break;
                }
            }
            return sb.ToString();
        }

        private static void Sezione(List<Blocco> b, string titolo, List<PuntoReport> punti)
        {
            if (punti.Count == 0) return;
            b.Add(new Blocco(TipoBlocco.Sezione, titolo));
            foreach (var p in punti)
                b.Add(new Blocco(TipoBlocco.Punto, p.Testo + (p.Consiglio.Length > 0 ? $" ({p.Consiglio})" : "")));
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
