// ModelloNonDisponibileException.cs
// In questo file definisco l'errore "modello non disponibile": quota finita, servizio occupato, modello inesistente o rete assente.
// Ho creato un tipo di errore apposta perché così il client con riserva capisce quando ha senso provare il modello successivo.
// Nel messaggio non metto mai la chiave né il testo inviato: solo il modello e il codice HTTP.

using System;

namespace InterviewSimulator.Valutazione.Modello
{
    public class ModelloNonDisponibileException : Exception
    {
        public string Modello { get; }
        // Codice HTTP (es. 429 = troppe richieste); 0 se la risposta non è arrivata (rete o tempo scaduto).
        public int CodiceHttp { get; }
        // Distinguo gli errori che nessun altro modello può risolvere: chiave sbagliata (401/403) e richiesta rifiutata (400,
        // che Gemini usa anche per "API key not valid"). In questi casi passare al modello di riserva sprecherebbe quota.
        public bool NonRecuperabile => CodiceHttp == 400 || CodiceHttp == 401 || CodiceHttp == 403;

        public ModelloNonDisponibileException(string modello, int codiceHttp, string motivo, Exception? interna = null)
            : base($"Modello {modello} non disponibile ({(codiceHttp == 0 ? "nessuna risposta" : "HTTP " + codiceHttp)}): {motivo}", interna)
        {
            Modello = modello;
            CodiceHttp = codiceHttp;
        }
    }
}
