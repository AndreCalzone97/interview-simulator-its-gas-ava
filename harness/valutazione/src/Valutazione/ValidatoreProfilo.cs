// ValidatoreProfilo.cs
// In questo file controllo il profilo prima di iniziare il colloquio: corso esistente, consenso, scelte nelle liste
// previste e CV confermato. Restituisco un elenco di messaggi semplici, così la schermata può mostrarli allo studente.
// Completo anche famiglia e posizione partendo dal corso, perché non devono essere scritte a mano.

using System.Collections.Generic;
using System.Linq;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class ValidatoreProfilo
    {
        public const int MaxTestoLibero = 300;
        public const int MaxNome = 40;
        public const int MaxCampoBreve = 80;

        public static List<string> Verifica(Profilo p, ConfigValutazione config)
        {
            var errori = new List<string>();
            // Uso FirstOrDefault per cercare il corso: se non c'è ottengo null e lo segnalo con un messaggio chiaro.
            var corso = config.Corsi.FirstOrDefault(c => c.Id == p.CorsoId);
            if (corso is null) errori.Add("Scegli un corso dall'elenco.");
            else
            {
                p.Famiglia = corso.Famiglia;
                p.Posizione = corso.Posizione;
            }

            if (!p.Consenso) errori.Add("Spunta la casella del consenso in fondo per continuare.");
            if (!Profilo.FormeValide.Contains(p.Forma)) errori.Add("Scegli come vuoi che ci si rivolga a te.");
            if (!Profilo.LivelliValidi.Contains(p.Livello)) errori.Add("Scegli un livello tra base, intermedio e avanzato.");
            if (p.Paure.Any(x => !Profilo.PaureStandard.Contains(x))) errori.Add("Una delle preoccupazioni non è tra quelle previste.");
            if (p.Obiettivo != null && !Profilo.ObiettiviStandard.Contains(p.Obiettivo)) errori.Add("L'obiettivo non è tra quelli previsti.");
            if (p.Anno.HasValue && p.Anno != 1 && p.Anno != 2) errori.Add("Indica se sei al primo o al secondo anno.");
            if (p.PuntiForza.Count > config.Opzioni.MaxPuntiForza)
                errori.Add($"Scegli al massimo {config.Opzioni.MaxPuntiForza} punti di forza.");
            // Accetto solo i punti di forza proposti per il corso scelto: così il recruiter riceve scelte conosciute.
            if (corso != null && p.PuntiForza.Any(id => !config.Opzioni.PuntiForzaPer(corso.Famiglia).Any(o => o.Id == id)))
                errori.Add("Uno dei punti di forza non è tra quelli proposti per il tuo corso.");
            if (p.Cv != null && !p.Cv.Confermati) errori.Add("Controlla e conferma i dati del CV.");
            if ((p.PauraLibera?.Length ?? 0) > MaxTestoLibero || (p.ObiettivoLibero?.Length ?? 0) > MaxTestoLibero)
                errori.Add($"I testi liberi possono avere al massimo {MaxTestoLibero} caratteri.");
            if (string.IsNullOrWhiteSpace(p.Nome) || string.IsNullOrWhiteSpace(p.InizialeCognome))
                errori.Add("Scrivi il nome e l'iniziale del cognome: servono solo per ritrovare il profilo.");
            // Chiedo solo l'iniziale: il cognome intero sarebbe un dato personale in più che non serve.
            else if (p.InizialeCognome.Trim().Length != 1 || !char.IsLetter(p.InizialeCognome.Trim()[0]))
                errori.Add("Del cognome basta l'iniziale (una lettera).");
            if ((p.Nome?.Length ?? 0) > MaxNome) errori.Add($"Il nome può avere al massimo {MaxNome} caratteri.");
            if ((p.ColloquioReale?.Azienda?.Length ?? 0) > MaxCampoBreve || (p.ColloquioReale?.Ruolo?.Length ?? 0) > MaxCampoBreve)
                errori.Add($"Azienda e ruolo del colloquio vero possono avere al massimo {MaxCampoBreve} caratteri.");
            return errori;
        }
    }
}
