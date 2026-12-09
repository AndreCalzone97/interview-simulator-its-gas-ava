// AnonimizzatoreCv.cs
// In questo file tolgo dal testo del CV i dati personali prima di mandarlo al modello AI: email, telefoni, link,
// righe con età, data di nascita o indirizzo, e la riga con il nome dello studente.
// L'ho fatto perché al modello servono competenze ed esperienze, non chi è la persona: meno dati inviamo, meno rischi.
// È un filtro a regole, quindi può non coprire ogni formato: per questo anche il prompt chiede di non riportare dati personali.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione
{
    public static class AnonimizzatoreCv
    {
        private static readonly Regex Email = new Regex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}");
        private static readonly Regex Link = new Regex(@"(https?://\S+|www\.\S+|\b[\w.\-]*linkedin\.com\S*)", RegexOptions.IgnoreCase);
        // Candidati telefono: cifre con spazi, punti, trattini. Li tolgo solo se hanno almeno 8 cifre e non sono un intervallo di anni.
        private static readonly Regex Telefono = new Regex(@"\+?\d[\d\s.\-/()]{5,}\d");
        private static readonly Regex AnniIntervallo = new Regex(@"^\s*(19|20)\d{2}\s*[-/]\s*(19|20)\d{2}\s*$");
        private static readonly Regex RigaPersonale = new Regex(
            @"\b(età|eta'|nato|nata|data di nascita|luogo di nascita|indirizzo|residenza|domicilio|telefono|cellulare|tel\.|e-?mail|nazionalità|codice fiscale|stato civile|patente)\s*[:\-]",
            RegexOptions.IgnoreCase);

        /// <summary>Restituisce il testo senza dati personali. <paramref name="nomi"/> sono nome (e cognome, se noto) dello studente.</summary>
        public static string Pulisci(string testo, IEnumerable<string>? nomi = null)
        {
            var nomiValidi = (nomi ?? Enumerable.Empty<string>()).Where(n => !string.IsNullOrWhiteSpace(n) && n.Trim().Length >= 2).Select(n => n.Trim()).ToList();
            var righe = testo.Replace("\r", "").Split('\n').ToList();

            // La prima riga di un CV di solito è il nome: se non conosco il nome dello studente, la tolgo per prudenza.
            if (nomiValidi.Count == 0 && righe.Count > 1) righe.RemoveAt(0);

            // Uso un filtro riga per riga: una riga con etichette personali ("Età:", "Indirizzo:") o con il nome sparisce tutta.
            var tenute = righe.Where(r => !RigaPersonale.IsMatch(r)
                                         && !nomiValidi.Any(n => Regex.IsMatch(r, @"\b" + Regex.Escape(n) + @"\b", RegexOptions.IgnoreCase)));
            return PulisciVoce(string.Join("\n", tenute));
        }

        /// <summary>Toglie email, telefoni e link da una frase (uso questo anche sulle voci restituite dal modello).</summary>
        public static string PulisciVoce(string testo)
        {
            var s = Email.Replace(testo, "[email rimossa]");
            s = Link.Replace(s, "[link rimosso]");
            s = Telefono.Replace(s, m => ContaCifre(m.Value) >= 8 && !AnniIntervallo.IsMatch(m.Value) ? "[numero rimosso]" : m.Value);
            return s.Trim();
        }

        private static int ContaCifre(string s) => s.Count(char.IsDigit);
    }
}
