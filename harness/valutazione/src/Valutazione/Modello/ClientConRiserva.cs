// ClientConRiserva.cs
// In questo file metto in fila più modelli: provo il primo e, se non è disponibile (quota, servizio occupato,
// modello ritirato), passo al successivo. L'ho fatto perché la quota gratuita di Gemini può finire durante la demo.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InterviewSimulator.Valutazione.Modello
{
    public class ClientConRiserva : IModelClient
    {
        private readonly IReadOnlyList<IModelClient> _modelli;

        public ClientConRiserva(IEnumerable<IModelClient> modelli)
        {
            _modelli = modelli.ToList();
            if (_modelli.Count == 0) throw new ArgumentException("Serve almeno un modello.", nameof(modelli));
            NomeModello = _modelli[0].NomeModello;
        }

        // Il nome è quello dell'ultimo modello che ha risposto: chi scrive il registro di controllo lo legge subito dopo la chiamata.
        // Attenzione: è uno stato condiviso, quindi vale solo se i turni si valutano uno alla volta (come oggi).
        public string NomeModello { get; private set; }

        public async Task<string> InviaAsync(RichiestaModello richiesta, CancellationToken ct = default)
        {
            ModelloNonDisponibileException? ultimo = null;
            // Uso un ciclo semplice sui modelli in ordine: mi fermo al primo che risponde.
            foreach (var modello in _modelli)
            {
                try
                {
                    var testo = await modello.InviaAsync(richiesta, ct).ConfigureAwait(false);
                    NomeModello = modello.NomeModello;
                    return testo;
                }
                catch (ModelloNonDisponibileException e)
                {
                    ultimo = e;
                    // Con una chiave sbagliata o una richiesta rifiutata tutti i modelli falliranno allo stesso modo: mi fermo.
                    if (e.NonRecuperabile) break;
                }
            }
            throw ultimo!;
        }
    }
}
