// IModelClient.cs
// In questo file definisco come il programma parla con un modello AI, senza legarmi a un fornitore preciso.
// Ho scelto un'interfaccia perché così posso usare Gemini nel simulatore, Claude come alternativa
// e un "finto modello" nei test, senza cambiare il resto del codice.

using System.Threading;
using System.Threading.Tasks;

namespace InterviewSimulator.Valutazione.Modello
{
    /// <summary>Una richiesta al modello: istruzioni di sistema e messaggio.</summary>
    public class RichiestaModello
    {
        public string Sistema { get; set; } = "";
        public string Messaggio { get; set; } = "";
        public int MaxToken { get; set; } = 2048;
    }

    /// <summary>Un modello AI che riceve una richiesta e restituisce testo (di solito JSON).</summary>
    public interface IModelClient
    {
        // Uso un metodo asincrono (Task) perché la risposta arriva da internet: così Unity non si blocca mentre aspetta.
        Task<string> InviaAsync(RichiestaModello richiesta, CancellationToken ct = default);

        // Il nome del modello serve al registro di controllo, per sapere chi ha dato ogni giudizio.
        string NomeModello { get; }
    }
}
