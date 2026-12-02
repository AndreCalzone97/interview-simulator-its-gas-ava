// FakeModelClient.cs
// In questo file creo un "finto modello" che risponde con testi preparati in anticipo.
// Lo uso nei test e nella demo senza chiave: le prove sono ripetibili, veloci e non consumano la quota di Gemini.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InterviewSimulator.Valutazione.Modello
{
    public class FakeModelClient : IModelClient
    {
        // Uso una coda: la prima chiamata riceve la prima risposta, la seconda la seconda, e così via.
        private readonly Queue<string> _risposte;

        public FakeModelClient(params string[] risposte) => _risposte = new Queue<string>(risposte);

        /// <summary>Le richieste ricevute: nei test controllo cosa il programma ha davvero inviato.</summary>
        public List<RichiestaModello> Ricevute { get; } = new List<RichiestaModello>();

        public string NomeModello => "finto";

        public Task<string> InviaAsync(RichiestaModello richiesta, CancellationToken ct = default)
        {
            Ricevute.Add(richiesta);
            // Se finiscono le risposte preparate lo segnalo subito: vuol dire che il test chiama il modello più del previsto.
            if (_risposte.Count == 0)
                throw new InvalidOperationException("Il finto modello non ha più risposte preparate.");
            return Task.FromResult(_risposte.Dequeue());
        }
    }
}
