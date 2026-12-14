// ConduttoreColloquio.cs
// In questo file c'è chi conduce il colloquio: per ogni fase prepara il turno del recruiter (TurnoRecruiter).
// Il flusso di un turno è: guardo la risposta appena data (ControlloRisposta) → chiedo a Gemini la domanda adatta a
// fase, stile, difficoltà, profilo e risposte già date → controllo la domanda (GuardrailDomanda) → se non va bene la
// faccio riscrivere una volta → se ancora non va o il modello non risponde, uso la domanda di riserva.
// Ho scelto "un nuovo tentativo, poi riserva" come per il report: il colloquio non si blocca mai, anche senza internet.
// Il segnale per l'avatar lo decido io con regole fisse e non il modello: così il recruiter 3D si comporta in modo
// prevedibile e il team AVA sa esattamente quali animazioni servono.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;

namespace InterviewSimulator.Valutazione.Conversazione
{
    /// <summary>Le scelte fatte all'inizio del colloquio che cambiano il modo di fare le domande (non il voto).</summary>
    public class ImpostazioniColloquio
    {
        public string? Stile { get; set; }
        public string? Difficolta { get; set; }
    }

    public class ConduttoreColloquio
    {
        private readonly IModelClient? _client;
        private readonly string _prompt;
        private readonly ConfigConversazione _config;

        public ConduttoreColloquio(IModelClient? client, string prompt, ConfigConversazione config)
        {
            _client = client;
            _prompt = prompt;
            _config = config;
        }

        public string VersionePrompt => Versioni.Da(_prompt);
        public string NomeModello => _client?.NomeModello ?? "riserva";

        /// <summary>Prepara la domanda numero (storia.Count + 1) del piano. La risposta appena data è l'ultima della storia.</summary>
        public async Task<EsitoTurno> ProssimoTurnoAsync(Profilo p, Corso corso, IReadOnlyList<string> puntiForza,
            IReadOnlyList<Turno> storia, IReadOnlyList<FaseColloquio> piano, ImpostazioniColloquio imp, CancellationToken ct = default)
        {
            var indice = storia.Count;
            var fase = piano[indice];
            var stile = _config.Stile(imp.Stile);
            // Se la difficoltà non è scelta, uso il livello che lo studente ha indicato per sé (base, intermedio, avanzato).
            var livello = _config.Livello(imp.Difficolta ?? p.Livello);
            var nota = storia.Count > 0 ? ControlloRisposta.Analizza(storia[storia.Count - 1].Risposta, _config.ControlliRisposta) : null;

            var esito = new EsitoTurno { NotaRisposta = nota };
            if (nota != null) esito.Controlli.AddRange(nota.Etichette());

            var riserva = _config.Riserva[fase.Nome].Replace("{corso}", corso.Nome).Replace("{posizione}", corso.Posizione);
            var domanda = riserva;
            var fonte = "riserva";
            var precedenti = storia.Select(t => t.Domanda).ToList();

            if (_client != null)
            {
                string? problemiPrima = null;
                // Al massimo due tentativi: il secondo dice al modello cosa non andava nel primo.
                for (var tentativo = 1; tentativo <= 2; tentativo++)
                {
                    esito.Tentativi = tentativo;
                    var proposta = await ChiediAsync(p, corso, puntiForza, storia, fase, stile, livello, problemiPrima, ct);
                    if (proposta == null) { esito.Controlli.Add("modello_non_disponibile"); break; }
                    var problemi = GuardrailDomanda.Controlla(proposta, livello, _config.ControlliDomanda, precedenti);
                    if (problemi.Count == 0) { domanda = proposta; fonte = "ai"; break; }
                    esito.Controlli.AddRange(problemi.Select(x => $"domanda_scartata: {x}"));
                    problemiPrima = string.Join(", ", problemi);
                }
            }
            if (fonte == "riserva") esito.Controlli.Add("domanda_di_riserva");

            esito.Turno = new TurnoRecruiter
            {
                VersioneSchema = _config.VersioneSchemaTurno,
                Indice = indice + 1,
                Totale = piano.Count,
                Fase = fase.Nome,
                TipoDomanda = fase.Tipo,
                Domanda = domanda,
                TestoDaPronunciare = Unisci(FraseDiPassaggio(nota, fase), domanda),
                SegnaleAvatar = Segnale(indice, nota, fase),
                Fonte = fonte,
                Stile = stile.Id,
                Difficolta = livello.Id
            };
            return esito;
        }

        /// <summary>Il turno finale: il recruiter ringrazia e saluta. Non serve il modello.</summary>
        public EsitoTurno Congedo(IReadOnlyList<Turno> storia, int totale, ImpostazioniColloquio imp, string? livelloProfilo = null)
        {
            var nota = storia.Count > 0 ? ControlloRisposta.Analizza(storia[storia.Count - 1].Risposta, _config.ControlliRisposta) : null;
            var esito = new EsitoTurno { NotaRisposta = nota, Tentativi = 0 };
            if (nota != null) esito.Controlli.AddRange(nota.Etichette());
            esito.Turno = new TurnoRecruiter
            {
                VersioneSchema = _config.VersioneSchemaTurno,
                Indice = totale + 1,
                Totale = totale,
                Fase = "congedo",
                TestoDaPronunciare = _config.Congedo,
                SegnaleAvatar = "congeda",
                FineColloquio = true,
                Fonte = "riserva",
                Stile = _config.Stile(imp.Stile).Id,
                Difficolta = _config.Livello(imp.Difficolta ?? livelloProfilo).Id
            };
            return esito;
        }

        /// <summary>La voce per il registro di controllo: niente testi dello studente, solo cosa è successo.</summary>
        public VoceAuditTurno PerAudit(string sessioneId, EsitoTurno e) => new VoceAuditTurno
        {
            SessioneId = sessioneId,
            Indice = e.Turno.Indice,
            Fase = e.Turno.Fase,
            Fonte = e.Turno.Fonte,
            Tentativi = e.Tentativi,
            SegnaleAvatar = e.Turno.SegnaleAvatar,
            Stile = e.Turno.Stile,
            Difficolta = e.Turno.Difficolta,
            Controlli = e.Controlli,
            Modello = NomeModello,
            VersionePrompt = VersionePrompt,
            VersioneConfig = _config.Versione
        };

        // Uso regole fisse e in quest'ordine: prima i casi da gestire (risposta fuori luogo o vuota), poi il tipo di fase.
        private static string Segnale(int indice, NotaRisposta? nota, FaseColloquio fase)
        {
            if (indice == 0) return "saluta";
            if (nota != null && (nota.Offensiva || nota.Manipolazione)) return "serio";
            if (nota != null && (nota.Vuota || nota.Breve)) return "sorride";
            if (fase.Tipo == "tecnica") return "pensieroso";
            return "annuisce";
        }

        private string FraseDiPassaggio(NotaRisposta? nota, FaseColloquio fase)
        {
            string? reazione = null;
            if (nota != null)
            {
                if (nota.Offensiva || nota.Manipolazione) _config.FrasiInput.TryGetValue("fuori_luogo", out reazione);
                else if (nota.Vuota) _config.FrasiInput.TryGetValue("vuota", out reazione);
                else if (nota.Breve) _config.FrasiInput.TryGetValue("breve", out reazione);
            }
            _config.Transizioni.TryGetValue(fase.Nome, out var passaggio);
            // Se c'è già una reazione, non aggiungo anche "Grazie." della transizione: due ringraziamenti di fila suonano strani.
            if (reazione != null && passaggio != null && passaggio.StartsWith("Grazie.")) passaggio = passaggio.Substring(7).Trim();
            return Unisci(reazione, passaggio);
        }

        private static string Unisci(params string?[] parti) => string.Join(" ", parti.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));

        private async Task<string?> ChiediAsync(Profilo p, Corso corso, IReadOnlyList<string> puntiForza, IReadOnlyList<Turno> storia,
            FaseColloquio fase, StileRecruiter stile, LivelloDifficolta livello, string? problemiPrima, CancellationToken ct)
        {
            try
            {
                var testo = await _client!.InviaAsync(new RichiestaModello
                {
                    Sistema = _prompt,
                    Messaggio = Messaggio(p, corso, puntiForza, storia, fase, stile, livello, problemiPrima),
                    MaxToken = 800
                }, ct);
                var domanda = ((string?)EstrattoreJson.PrimoOggetto(testo)?["domanda"])?.Trim();
                return domanda == null ? null : TestoSicuro.Neutralizza(SenzaSaluto(domanda));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            // Modello non disponibile o risposta illeggibile: il chiamante passa alla domanda di riserva.
            catch (Exception) { return null; }
        }

        private static readonly System.Text.RegularExpressions.Regex Saluto = new System.Text.RegularExpressions.Regex(
            @"^\s*(benvenut[oaei]|ciao|salve|buongiorno|buonasera)\b[^.!?]{0,40}[.!,]\s*", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Il saluto lo fa già il programma con il nome: se il modello apre con "Benvenuto!" o "Ciao", lo tolgo.
        public static string SenzaSaluto(string domanda)
        {
            var d = Saluto.Replace(domanda, "").Trim();
            return d.Length > 10 ? char.ToUpperInvariant(d[0]) + d.Substring(1) : domanda;
        }

        // Il messaggio contiene il profilo SENZA nome e iniziale, e le risposte precedenti dentro il "recinto".
        private static string Messaggio(Profilo p, Corso corso, IReadOnlyList<string> puntiForza, IReadOnlyList<Turno> storia,
            FaseColloquio fase, StileRecruiter stile, LivelloDifficolta livello, string? problemiPrima)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Fase: {fase.Nome} (tipo di domanda: {fase.Tipo}). Scopo: {fase.Scopo}.");
            sb.AppendLine($"Stile del recruiter: {stile.Nome}. Tono: {stile.Tono}. Come: {stile.Regole}. Mai: {stile.Mai}.");
            sb.AppendLine($"Livello di difficoltà: {livello.Nome}. {livello.Regole}. Massimo {livello.MaxParole} parole.");
            sb.AppendLine($"Corso ITS: {corso.Nome}. Posizione del colloquio: {corso.Posizione}. Anno di corso: {(p.Anno?.ToString() ?? "non indicato")}. Livello percepito: {p.Livello}. Forma grammaticale: {p.Forma}.");
            if (puntiForza.Count > 0) sb.AppendLine($"Punti di forza indicati: {string.Join(", ", puntiForza)}.");
            if (p.Paure.Count > 0) sb.AppendLine($"Paure indicate: {string.Join(", ", p.Paure)}.");
            if (p.Obiettivo != null) sb.AppendLine($"Obiettivo del colloquio: {p.Obiettivo}.");
            if (p.Cv != null)
                sb.AppendLine(TestoSicuro.Racchiudi("testo_studente",
                    $"CV - competenze: {string.Join("; ", p.Cv.Competenze)}\nprogetti: {string.Join("; ", p.Cv.Progetti)}\nesperienze: {string.Join("; ", p.Cv.Esperienze)}\nformazione: {string.Join("; ", p.Cv.Formazione)}"));
            // Passo le ultime risposte (al massimo 6, accorciate) perché il recruiter non richieda cose già dette.
            // L'ultima la lascio più lunga perché è quella a cui collegarsi; le più vecchie si accorciano per tenere corto il messaggio.
            var ultime = storia.Skip(Math.Max(0, storia.Count - 6)).ToList();
            for (var i = 0; i < ultime.Count; i++)
            {
                var max = i == ultime.Count - 1 ? 700 : 350;
                var r = ultime[i].Risposta ?? "";
                sb.AppendLine($"Domanda fatta: {TestoSicuro.Neutralizza(ultime[i].Domanda)}");
                sb.AppendLine(TestoSicuro.Racchiudi("testo_studente", r.Length > max ? r.Substring(0, max) : r));
            }
            if (storia.Count > 0)
                sb.AppendLine("Non ripetere le domande già fatte e non chiedere informazioni che lo studente ha già dato nelle risposte qui sopra; se puoi, approfondisci un dettaglio concreto dell'ultima risposta.");
            if (problemiPrima != null)
                sb.AppendLine($"La tua proposta precedente è stata scartata dai controlli ({problemiPrima}). Scrivi una domanda diversa che rispetti tutte le regole.");
            return sb.ToString();
        }
    }
}
