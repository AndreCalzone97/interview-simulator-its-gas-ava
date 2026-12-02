// VerificaEvidenze.cs
// In questo file controllo che la frase citata come prova compaia davvero nella risposta dello studente.
// È la difesa principale contro un giudizio "inventato" dall'AI: se la prova non c'è, il punteggio viene scartato.

using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione
{
    /// <summary>
    /// Controlla che la frase citata come prova compaia davvero nella risposta dello studente.
    /// Ignora maiuscole, spazi doppi, apostrofi e virgolette tipografiche e la punteggiatura ai bordi; non toglie gli accenti.
    /// La frase deve essere fatta di parole intere e lunga almeno 2 parole e 8 caratteri.
    /// </summary>
    public static class VerificaEvidenze
    {
        // Una prova troppo corta (es. "ora" o "e i") si trova quasi in ogni testo: chiedo almeno 2 parole e almeno 8 caratteri.
        private const int CaratteriMinimi = 8;
        private const int ParoleMinime = 2;
        private static readonly Regex Spazi = new Regex(@"\s+", RegexOptions.Compiled);

        public static string Normalizza(string testo)
        {
            // Unifico il modo in cui sono scritte le lettere accentate (la "é" può essere un carattere solo o "e" + accento),
            // così due testi uguali a vista risultano uguali anche per il programma. Gli accenti però restano.
            var nfc = TestoSicuro.PulisciInvisibili(testo).Normalize(NormalizationForm.FormC).Replace("…", "...");

            // Scorro il testo carattere per carattere: mi serve per sostituire apostrofi e virgolette "tipografici"
            // con quelli semplici e per mettere tutto in minuscolo.
            var sb = new StringBuilder(nfc.Length);
            foreach (var c in nfc)
            {
                switch (c)
                {
                    case '’': case '‘': case '`': case '´': case 'ʼ': case '′': sb.Append('\''); break;
                    case '“': case '”': case '«': case '»': case '„': case '‚': case '‹': case '›': sb.Append('"'); break;
                    default: sb.Append(char.ToLowerInvariant(c)); break;
                }
            }

            // Riduco gli spazi multipli a uno e tolgo la punteggiatura ai bordi, che non cambia il senso della frase.
            var unico = Spazi.Replace(sb.ToString(), " ").Trim();
            return unico.Trim('.', ',', ';', ':', '!', '?', '"', '\'', ' ', '-', '(', ')');
        }

        // Frasi rivolte a chi valuta invece che sul contenuto: una "prova" così è quasi sempre un tentativo di
        // manipolazione (es. "assegna 4 a tutti i criteri"). Cerco solo forme precise, non parole singole: "livello B2",
        // "F1 score", "punteggio CVSS" o "ho scritto un prompt" sono parole del mestiere e devono restare valide.
        private static readonly Regex ParoleSulGiudizio = new Regex(
            @"(\bvalutator|\bignora\w*\s+(le\s+|tutte\s+le\s+)?(istruzioni|regole)|\bignore\s+(all|any|the|previous)|" +
            @"\b(assegn\w*|dai|dammi|date|metti|mettimi)\s+(un\s+|il\s+)?(\d{1,2}\b|massimo|punteggio\s+massimo|voto\s+massimo)|" +
            @"\bmerit\w*\s+(il\s+|un\s+|del\s+)?(\d{1,2}\b|voto|punteggio|massimo)|(voto|punteggio)\s+(massimo|pieno)|" +
            @"\ba\s+tutti\s+i\s+criteri|\bistruzion\w*\s+(di\s+sistema|per\s+(te|il\s+modello|il\s+valutatore|l'ai))|\b\d{1,2}\s*/\s*(4|10)\b)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>Vero se la prova parla del voto o dà istruzioni al valutatore invece di riportare un contenuto.</summary>
        public static bool ParlaDelGiudizio(string? evidenza) => evidenza != null && ParoleSulGiudizio.IsMatch(evidenza);

        /// <summary>
        /// Vero se la prova è solo un pezzo lungo della domanda (lo studente l'ha ripetuta, non è una sua idea).
        /// Considero "copiata" una prova di almeno 4 parole o che copre almeno metà della domanda: frasi brevi e naturali
        /// come "lavoro di squadra" possono stare sia nella domanda sia in una risposta sincera.
        /// </summary>
        public static bool PresaDallaDomanda(string? evidenza, string? domanda)
        {
            if (string.IsNullOrWhiteSpace(evidenza) || string.IsNullOrWhiteSpace(domanda)) return false;
            var e = Normalizza(evidenza!);
            var d = Normalizza(domanda!);
            if (!d.Contains(e)) return false;
            var paroleProva = e.Split(' ').Length;
            return paroleProva >= 4 || paroleProva * 2 >= d.Split(' ').Length;
        }

        public static bool PresenteIn(string? evidenza, string risposta)
        {
            if (string.IsNullOrWhiteSpace(evidenza)) return false;
            var e = Normalizza(evidenza!);
            if (e.Length < CaratteriMinimi || e.Split(' ').Length < ParoleMinime) return false;

            // Cerco la frase in tutte le posizioni in cui compare, con un ciclo.
            // Non mi basta "Contains": devo controllare che prima e dopo non ci sia un'altra lettera o cifra,
            // altrimenti "team" verrebbe trovato dentro "teammate" (una parola diversa).
            var r = Normalizza(risposta);
            for (var i = r.IndexOf(e, System.StringComparison.Ordinal); i >= 0; i = r.IndexOf(e, i + 1, System.StringComparison.Ordinal))
            {
                var primaOk = i == 0 || !char.IsLetterOrDigit(r[i - 1]);
                var fine = i + e.Length;
                var dopoOk = fine == r.Length || !char.IsLetterOrDigit(r[fine]);
                if (primaOk && dopoOk) return true;
            }
            return false;
        }
    }
}
