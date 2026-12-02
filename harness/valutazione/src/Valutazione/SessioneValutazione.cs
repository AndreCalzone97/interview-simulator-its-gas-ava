// SessioneValutazione.cs
// In questo file metto in fila tutto il lavoro di fine colloquio: valuto ogni risposta, calcolo voto e livello,
// faccio scrivere il report, preparo il riepilogo da scaricare e scrivo il registro di controllo.
// L'ho raccolto in una sola classe perché così la demo da terminale e Unity usano esattamente lo stesso percorso.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;

namespace InterviewSimulator.Valutazione
{
    /// <summary>Tutto ciò che serve alla schermata finale.</summary>
    public class RisultatoSessione
    {
        public List<ValutazioneTurno> Valutazioni { get; set; } = new List<ValutazioneTurno>();
        public EsitoVoto Esito { get; set; } = new EsitoVoto();
        public Report Report { get; set; } = new Report();
        public string Riepilogo { get; set; } = "";
    }

    public class SessioneValutazione
    {
        private readonly IModelClient _client;
        private readonly ConfigValutazione _config;
        private readonly Valutatore _valutatore;
        private readonly GeneratoreReport _generatore;
        private readonly RegistroAudit? _audit;

        // Un codice casuale per la sessione: nel registro identifica il colloquio senza dire chi è lo studente.
        public string SessioneId { get; } = Guid.NewGuid().ToString("N").Substring(0, 12);

        public SessioneValutazione(IModelClient client, ConfigValutazione config, string promptValutatore, string promptReport, RegistroAudit? audit = null)
        {
            _client = client;
            _config = config;
            _valutatore = new Valutatore(client, config, promptValutatore);
            _generatore = new GeneratoreReport(client, promptReport, config.Modello.MaxToken);
            _audit = audit;
        }

        /// <summary>Valuta il colloquio concluso e prepara report e riepilogo. Non lancia eccezioni per problemi del modello.</summary>
        public async Task<RisultatoSessione> ConcludiAsync(Profilo profilo, IReadOnlyList<Turno> turni, CancellationToken ct = default)
        {
            var risultato = new RisultatoSessione();

            // Valuto i turni uno alla volta, non in parallelo: rispetto il limite di richieste al minuto della quota
            // gratuita e il nome del modello letto per il registro resta quello della chiamata appena fatta.
            foreach (var turno in turni)
            {
                var v = await _valutatore.ValutaAsync(turno, profilo.Famiglia, ct).ConfigureAwait(false);
                risultato.Valutazioni.Add(v);
                _audit?.Scrivi(new VoceAudit
                {
                    SessioneId = SessioneId,
                    TurnoId = turno.Id,
                    VersioneRubrica = _config.Rubrica.Versione,
                    VersionePrompt = _valutatore.VersionePrompt,
                    Modello = v.Stato == StatoValutazione.NonValutabile ? "nessuno" : _client.NomeModello,
                    Stato = v.Stato.ToString(),
                    Punteggi = PerRegistro(v.Punteggi, profilo),
                    EsitoControlli = EsitoControlli(v)
                });
            }

            risultato.Esito = CalcolatoreVoto.Calcola(risultato.Valutazioni, _config.Rubrica);
            risultato.Report = await _generatore.GeneraAsync(profilo, turni, risultato.Valutazioni, risultato.Esito, _config.Rubrica, ct).ConfigureAwait(false);
            risultato.Riepilogo = Riepilogo.ComeTesto(turni, risultato.Valutazioni, risultato.Report);

            // Una riga finale per il report: dice se l'ha scritto il modello o se è stato usato quello di riserva.
            _audit?.Scrivi(new VoceAudit
            {
                SessioneId = SessioneId,
                TurnoId = "report",
                VersioneRubrica = _config.Rubrica.Versione,
                VersionePrompt = _generatore.VersionePrompt,
                Modello = risultato.Report.DiRiserva ? "riserva" : _client.NomeModello,
                Stato = risultato.Report.DiRiserva ? "DiRiserva" : "Generato",
                EsitoControlli = new List<string> { $"voto={risultato.Esito.Voto?.ToString() ?? "-"}", $"parziale={risultato.Esito.Parziale}" }
            });
            return risultato;
        }

        // Le prove sono frasi copiate dalla risposta: possono contenere il nome o un contatto ("mi chiamo Luca, scrivetemi a...").
        // Nel registro tengo le prove, che servono a controllare il voto, ma tolgo email, telefoni, link e il nome dello studente.
        private static List<PunteggioCriterio> PerRegistro(IEnumerable<PunteggioCriterio> punteggi, Profilo profilo) =>
            punteggi.Select(p => new PunteggioCriterio
            {
                Criterio = p.Criterio,
                Punteggio = p.Punteggio,
                NonValutabile = p.NonValutabile,
                Evidenza = p.Evidenza is null ? null : SenzaNome(AnonimizzatoreCv.PulisciVoce(p.Evidenza), profilo.Nome),
                Motivazione = SenzaNome(AnonimizzatoreCv.PulisciVoce(p.Motivazione), profilo.Nome)
            }).ToList();

        private static string SenzaNome(string testo, string nome) =>
            string.IsNullOrWhiteSpace(nome) || nome.Trim().Length < 2
                ? testo
                : System.Text.RegularExpressions.Regex.Replace(testo, @"\b" + System.Text.RegularExpressions.Regex.Escape(nome.Trim()) + @"\b", "[nome]",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Riassumo i controlli in poche parole: quanti punteggi validi e quanti scartati (e perché), oppure il motivo.
        private static List<string> EsitoControlli(ValutazioneTurno v)
        {
            if (v.Stato != StatoValutazione.Valutato) return new List<string> { v.Motivo ?? v.Stato.ToString() };
            var scartati = v.Punteggi.Where(p => p.Punteggio is null && !p.NonValutabile).ToList();
            var esito = new List<string> { $"validi={v.Punteggi.Count(p => p.Punteggio.HasValue)}", $"scartati={scartati.Count}" };
            esito.AddRange(scartati.Select(p => $"{p.Criterio}: {p.Motivazione.Split('.')[0]}"));
            return esito;
        }
    }
}
