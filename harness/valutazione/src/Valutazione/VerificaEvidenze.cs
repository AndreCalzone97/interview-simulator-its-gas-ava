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
    /// La frase deve essere fatta di parole intere e lunga almeno 2 parole o 8 caratteri.
    /// </summary>
    public static class VerificaEvidenze
    {
        // Una prova troppo corta (es. "ora") si trova quasi in ogni testo: chiedo almeno 2 parole oppure 8 caratteri.
        private const int CaratteriMinimi = 8;
        private const int ParoleMinime = 2;
        private static readonly Regex Spazi = new Regex(@"\s+", RegexOptions.Compiled);

        public static string Normalizza(string testo)
        {
            // Unifico il modo in cui sono scritte le lettere accentate (la "é" può essere un carattere solo o "e" + accento),
            // così due testi uguali a vista risultano uguali anche per il programma. Gli accenti però restano.
            var nfc = testo.Normalize(NormalizationForm.FormC).Replace("…", "...");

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

        public static bool PresenteIn(string? evidenza, string risposta)
        {
            if (string.IsNullOrWhiteSpace(evidenza)) return false;
            var e = Normalizza(evidenza!);
            if (e.Length < CaratteriMinimi && e.Split(' ').Length < ParoleMinime) return false;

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
