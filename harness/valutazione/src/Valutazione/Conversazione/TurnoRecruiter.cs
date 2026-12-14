// TurnoRecruiter.cs
// In questo file definisco il "contratto" di un turno del recruiter: il messaggio JSON che il simulatore manda alla
// pagina web e al recruiter 3D in Unreal. Ci sono il testo da pronunciare, la domanda, la fase, il segnale per l'avatar
// e se il colloquio è finito. L'ho tenuto piccolo e stabile, con un numero di versione, perché è il punto in cui il nostro
// lavoro si collega a quello del team AVA: se cambia, lo cambiamo insieme.

using System.Collections.Generic;

namespace InterviewSimulator.Valutazione.Conversazione
{
    public class TurnoRecruiter
    {
        public string VersioneSchema { get; set; } = "1.0";
        /// <summary>Numero della domanda (1, 2, ...). Nel turno di congedo è il totale + 1.</summary>
        public int Indice { get; set; }
        public int Totale { get; set; }
        public string Fase { get; set; } = "";
        public string TipoDomanda { get; set; } = "";
        /// <summary>Quello che l'avatar dice ad alta voce: frase di passaggio + domanda (oppure il congedo).</summary>
        public string TestoDaPronunciare { get; set; } = "";
        /// <summary>Solo la domanda, da mostrare scritta. Vuota nel turno di congedo.</summary>
        public string Domanda { get; set; } = "";
        /// <summary>Uno dei segnali di config/conversazione.json: saluta, neutro, annuisce, sorride, pensieroso, serio, congeda.</summary>
        public string SegnaleAvatar { get; set; } = "neutro";
        public bool FineColloquio { get; set; }
        /// <summary>"ai" se la domanda l'ha scritta il modello, "riserva" se è una domanda già pronta.</summary>
        public string Fonte { get; set; } = "riserva";
        public string Stile { get; set; } = "";
        public string Difficolta { get; set; } = "";
    }

    /// <summary>Il turno più quello che è successo per prepararlo (per il registro di controllo, non per Unreal).</summary>
    public class EsitoTurno
    {
        public TurnoRecruiter Turno { get; set; } = new TurnoRecruiter();
        public List<string> Controlli { get; set; } = new List<string>();
        public int Tentativi { get; set; }
        public NotaRisposta? NotaRisposta { get; set; }
    }
}
