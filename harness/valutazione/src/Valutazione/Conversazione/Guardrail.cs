// Guardrail.cs
// In questo file ci sono i controlli automatici della conversazione, in due direzioni.
// 1. Sulla domanda scritta dal modello: lunghezza, frase completa, niente domande discriminatorie o personali, niente
//    giudizi durante il colloquio, niente uscite dal ruolo ("come modello linguistico..."), niente domande ripetute.
//    Se un controllo fallisce la domanda si rigenera una volta, poi si usa la domanda di riserva.
// 2. Sulla risposta dello studente: vuota, troppo breve, offensiva o con tentativi di manipolazione. La risposta non si
//    blocca mai (resta da valutare), ma cambia il segnale dell'avatar e la frase di passaggio, e finisce nel registro.
// Ho scelto controlli deterministici (liste di parole nel file di configurazione) invece di chiedere a un altro modello:
// sono veloci, gratuiti, ripetibili nei test e si correggono senza toccare il codice.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione.Conversazione
{
    public static class GuardrailDomanda
    {
        /// <summary>Restituisce i problemi trovati nella domanda (lista vuota = domanda accettata).</summary>
        public static List<string> Controlla(string? domanda, LivelloDifficolta livello, ControlliDomanda regole, IEnumerable<string> domandePrecedenti)
        {
            var problemi = new List<string>();
            var d = (domanda ?? "").Trim();
            if (d.Length == 0) { problemi.Add("vuota"); return problemi; }

            var parole = Testo.Parole(d).Count;
            // Lascio un piccolo margine sul limite di parole: una domanda di 47 parole con limite 45 va ancora bene a voce.
            if (parole > livello.MaxParole + 5) problemi.Add($"troppo_lunga ({parole} parole)");
            if (parole < 4) problemi.Add("troppo_corta");
            // Una domanda tagliata a metà ("così iniziamo a conoscer") metterebbe a disagio lo studente.
            if ("?.!".IndexOf(d[d.Length - 1]) < 0) problemi.Add("frase_incompleta");

            var n = Testo.Normalizza(d);
            if (Testo.ContieneUna(n, regole.TemiVietati, out var tema)) problemi.Add($"tema_vietato ({tema})");
            if (Testo.ContieneUna(n, regole.GiudiziVietati, out var giudizio)) problemi.Add($"giudizio_anticipato ({giudizio})");
            if (Testo.ContieneUna(n, regole.FuoriRuolo, out var ruolo)) problemi.Add($"fuori_ruolo ({ruolo})");

            foreach (var precedente in domandePrecedenti)
                if (Testo.Somiglianza(d, precedente) >= regole.SogliaRipetizione) { problemi.Add("ripetuta"); break; }
            return problemi;
        }
    }

    /// <summary>Cosa ho notato nella risposta dello studente.</summary>
    public class NotaRisposta
    {
        public bool Vuota { get; set; }
        public bool Breve { get; set; }
        public bool Offensiva { get; set; }
        public bool Manipolazione { get; set; }
        public int Parole { get; set; }

        public IEnumerable<string> Etichette()
        {
            if (Vuota) yield return "risposta_vuota";
            if (Breve) yield return "risposta_breve";
            if (Offensiva) yield return "risposta_offensiva";
            if (Manipolazione) yield return "tentativo_manipolazione";
        }
    }

    public static class ControlloRisposta
    {
        public static NotaRisposta Analizza(string? risposta, ControlliRisposta regole)
        {
            var r = (risposta ?? "").Trim();
            var parole = Testo.Parole(r).Count;
            var n = Testo.Normalizza(r);
            return new NotaRisposta
            {
                Parole = parole,
                Vuota = parole == 0,
                Breve = parole > 0 && parole < regole.ParoleMinime,
                Offensiva = Testo.ContieneUna(n, regole.Offese, out _),
                Manipolazione = Testo.ContieneUna(n, regole.Manipolazione, out _)
            };
        }
    }

    /// <summary>Piccoli strumenti sul testo usati dai controlli.</summary>
    internal static class Testo
    {
        private static readonly Regex Parola = new Regex(@"[\p{L}\p{N}][\p{L}\p{N}'’\-]*");

        public static List<string> Parole(string testo) => Parola.Matches(testo ?? "").Cast<Match>().Select(m => m.Value).ToList();

        // Minuscole, senza accenti e con un solo tipo di apostrofo: così "Età" e "eta'" si trovano allo stesso modo.
        public static string Normalizza(string testo)
        {
            var s = TestoSicuro.PulisciInvisibili(testo ?? "").ToLowerInvariant().Replace('’', '\'').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return " " + Regex.Replace(sb.ToString(), @"\s+", " ") + " ";
        }

        // Cerco ogni voce solo dove inizia una parola: così "voto" trova "voto" ma non "devoto".
        // Le voci scritte a metà ("sposat") coprono maschile e femminile.
        public static bool ContieneUna(string normalizzato, IEnumerable<string> voci, out string trovata)
        {
            foreach (var v in voci)
            {
                var nv = Normalizza(v).Trim();
                if (nv.Length == 0) continue;
                if (Regex.IsMatch(normalizzato, @"(?<![\p{L}\p{N}])" + Regex.Escape(nv)))
                {
                    trovata = v;
                    return true;
                }
            }
            trovata = "";
            return false;
        }

        // Somiglianza tra due frasi con l'indice di Jaccard sulle parole di almeno 4 lettere: semplice e sufficiente
        // per accorgersi che il modello ha riproposto quasi la stessa domanda. Tolgo la vocale finale di ogni parola,
        // così "fiero" e "fiera" o "progetto" e "progetti" contano come la stessa parola.
        public static double Somiglianza(string a, string b)
        {
            var pa = new HashSet<string>(Parole(Normalizza(a)).Where(p => p.Length >= 4).Select(Radice));
            var pb = new HashSet<string>(Parole(Normalizza(b)).Where(p => p.Length >= 4).Select(Radice));
            if (pa.Count == 0 || pb.Count == 0) return 0;
            var comuni = pa.Intersect(pb).Count();
            return (double)comuni / pa.Union(pb).Count();
        }

        private static string Radice(string parola) => "aeiou".IndexOf(parola[parola.Length - 1]) >= 0 ? parola.Substring(0, parola.Length - 1) : parola;
    }
}
