// GeneratoreReport.cs
// In questo file chiedo al modello AI di scrivere il report finale a partire dai dati della valutazione.
// Il modello scrive le parole; voto e livello li metto io dal calcolo, e poi controllo il risultato con ControlliReport.
// Se il report non supera i controlli per due volte, o se il modello non risponde, uso il report di riserva costruito solo dai dati.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione
{
    public class GeneratoreReport
    {
        private readonly IModelClient _client;
        private readonly string _promptSistema;
        private readonly int _maxToken;

        public GeneratoreReport(IModelClient client, string promptSistema, int maxToken = 2048)
        {
            _client = client;
            _promptSistema = promptSistema;
            _maxToken = maxToken;
            // Come per il valutatore, leggo la versione del prompt per il registro di controllo.
            VersionePrompt = Versioni.Da(promptSistema);
        }

        public string VersionePrompt { get; }

        public async Task<Report> GeneraAsync(Profilo profilo, IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni,
            EsitoVoto esito, Rubrica rubrica, CancellationToken ct = default)
        {
            // Senza nessuna risposta valutata non c'è nulla da far scrivere al modello: uso subito il report di riserva.
            if (esito.RisposteValutate == 0)
                return ReportRiserva.Costruisci(turni, valutazioni, esito, rubrica, profilo.Forma);

            var messaggio = CostruisciMessaggio(profilo, turni, valutazioni, esito, rubrica);
            for (var tentativo = 1; tentativo <= 2; tentativo++)
            {
                try
                {
                    var testo = await _client.InviaAsync(new RichiestaModello
                    {
                        Sistema = _promptSistema,
                        Messaggio = tentativo == 1 ? messaggio : messaggio + "\n\nAttenzione: il report precedente non rispettava le regole. Rispetta numero dei punti, turni esistenti e voto indicato.",
                        MaxToken = _maxToken
                    }, ct).ConfigureAwait(false);

                    var json = EstrattoreJson.PrimoOggetto(testo);
                    if (json is null) continue;

                    // Ricostruisco il report dai campi del JSON. Voto e livello li prendo dal calcolo, anche se il modello ne scrive altri.
                    var report = DaJson(json, esito);
                    // La sintesi viene letta ad alta voce subito dopo "Hai ottenuto N su 10, livello …": tolgo un eventuale
                    // saluto iniziale e, se ripete voto o livello o manca, uso quella calcolata dai punteggi (meglio semplice che doppia).
                    report.Sintesi = SenzaSaluto(report.Sintesi);
                    var riserva = ReportRiserva.Costruisci(turni, valutazioni, esito, rubrica, profilo.Forma);
                    if (report.Sintesi.Length == 0 || CitaVotoOLivello(report.Sintesi))
                        report.Sintesi = riserva.Sintesi;
                    // Stessa regola per l'incoraggiamento finale, che viene letto anch'esso ad alta voce.
                    report.Incoraggiamento = SenzaSaluto(report.Incoraggiamento);
                    if (report.Incoraggiamento.Length == 0 || CitaVotoOLivello(report.Incoraggiamento))
                        report.Incoraggiamento = riserva.Incoraggiamento;
                    if (ControlliReport.Verifica(report, turni, esito).Count == 0)
                        return report;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (ModelloNonDisponibileException)
                {
                    // Tutti i modelli sono già stati provati: non ritento, uso subito il report di riserva.
                    break;
                }
                catch (Exception)
                {
                    // Errore di rete o JSON strano: non blocco il simulatore, passo al tentativo successivo o alla riserva.
                }
            }
            return ReportRiserva.Costruisci(turni, valutazioni, esito, rubrica, profilo.Forma);
        }

        private static readonly Regex Saluto = new Regex(@"^\s*(ciao|salve|buongiorno|buonasera)\b[^,.!]{0,30}[,.!]\s*", RegexOptions.IgnoreCase);
        private static readonly Regex VotoOLivello = new Regex(@"\b\d{1,3}\s*(/|su|out of)\s*10\b|quasi pront|da preparare", RegexOptions.IgnoreCase);

        internal static string SenzaSaluto(string testo)
        {
            var t = Saluto.Replace(testo, "").Trim();
            return t.Length > 0 ? char.ToUpperInvariant(t[0]) + t.Substring(1) : t;
        }
        internal static bool CitaVotoOLivello(string testo) => VotoOLivello.IsMatch(testo);

        // Preparo per il modello tutto ciò che serve, in forma compatta: profilo, esito e, per ogni turno, punteggi e motivazioni.
        // I testi scritti dallo studente (risposte e campi liberi del profilo) vanno dentro i "recinti" di TestoSicuro.
        private static string CostruisciMessaggio(Profilo profilo, IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, EsitoVoto esito, Rubrica rubrica)
        {
            var nomi = rubrica.Criteri.ToDictionary(c => c.Id, c => c.Nome);
            var sb = new StringBuilder();
            sb.AppendLine($"Corso: {profilo.CorsoId}. Forma grammaticale da usare: {profilo.Forma}. Paure indicate: {string.Join(", ", profilo.Paure)}. Obiettivo: {profilo.Obiettivo}.");
            // I punti di forza che lo studente pensa di avere: il report può confermarli o mostrare dove ancora non emergono.
            if (profilo.PuntiForza.Count > 0) sb.AppendLine($"Punti di forza indicati dallo studente: {string.Join(", ", profilo.PuntiForza)}.");
            if (!string.IsNullOrWhiteSpace(profilo.PauraLibera) || !string.IsNullOrWhiteSpace(profilo.ObiettivoLibero))
                sb.AppendLine(TestoSicuro.Racchiudi("testo_studente",
                    $"Paura: {Accorcia(profilo.PauraLibera ?? "", ValidatoreProfilo.MaxTestoLibero)}\nObiettivo: {Accorcia(profilo.ObiettivoLibero ?? "", ValidatoreProfilo.MaxTestoLibero)}"));
            sb.AppendLine(esito.Voto is int v
                ? $"Voto calcolato: {v}/10, livello: {esito.Livello}. Usa esattamente questi valori."
                : $"Report parziale: solo {esito.RisposteValutate} risposte valutate, nessun voto. Bastano 1 punto di forza e 1 passo per migliorare.");
            sb.AppendLine();
            foreach (var t in turni)
            {
                var val = valutazioni.FirstOrDefault(x => x.TurnoId == t.Id);
                sb.AppendLine($"[{t.Id}] Domanda: {TestoSicuro.Neutralizza(t.Domanda)}");
                sb.AppendLine(TestoSicuro.Racchiudi("risposta_candidato", Accorcia(t.Risposta ?? "", 400)));
                if (val is null || val.Stato != StatoValutazione.Valutato)
                {
                    sb.AppendLine($"Non valutata: {val?.Motivo ?? "nessuna valutazione"}");
                    continue;
                }
                // Anche prove e motivazioni vanno nel recinto: la prova è una frase dello studente e la motivazione
                // potrebbe ripeterla, quindi da qui potrebbe arrivare un'istruzione "di seconda mano".
                var righe = val.Punteggi.Where(p => p.Punteggio is int)
                    .Select(p => $"- {nomi.GetValueOrDefault(p.Criterio, p.Criterio)}: {p.Punteggio}/4. Prova: {p.Evidenza}. {p.Motivazione}");
                sb.AppendLine(TestoSicuro.Racchiudi("valutazione_turno", string.Join("\n", righe)));
            }
            return sb.ToString();
        }

        // Leggo i campi con LetturaJson: se il modello scrive un tipo sbagliato, il campo risulta vuoto e i controlli lo bocciano.
        private static Report DaJson(JObject j, EsitoVoto esito) => new Report
        {
            Voto = esito.Voto,
            Livello = esito.Livello,
            Parziale = esito.Parziale,
            FraseVoto = LetturaJson.Testo(j["frase_voto"]) ?? "",
            Sintesi = LetturaJson.Testo(j["sintesi"])?.Trim() ?? "",
            Incoraggiamento = LetturaJson.Testo(j["incoraggiamento"])?.Trim() ?? "",
            CollegamentoObiettivo = LetturaJson.Testo(j["collegamento_obiettivo"]) ?? "",
            GiudiziCriteri = (j["giudizi_criteri"] as JArray)?.OfType<JObject>()
                .Select(g => new GiudizioCriterio { Criterio = LetturaJson.Testo(g["criterio"]) ?? "", Giudizio = LetturaJson.Testo(g["giudizio"]) ?? "" }).ToList()
                ?? new List<GiudizioCriterio>(),
            PuntiForza = Punti(j["punti_forza"]),
            Miglioramenti = Punti(j["miglioramenti"]),
            ProssimiPassi = (j["prossimi_passi"] as JArray)?.Select(LetturaJson.Testo).Where(s => !string.IsNullOrEmpty(s)).Select(s => s!).ToList() ?? new List<string>()
        };

        private static List<PuntoReport> Punti(JToken? token) =>
            (token as JArray)?.OfType<JObject>().Select(p => new PuntoReport
            {
                TurnoId = LetturaJson.Testo(p["turno_id"]) ?? "",
                Testo = LetturaJson.Testo(p["testo"]) ?? "",
                Consiglio = LetturaJson.Testo(p["consiglio"]) ?? ""
            }).ToList() ?? new List<PuntoReport>();

        // Accorcio le risposte molto lunghe nel messaggio: il modello ha già punteggi e prove, non serve tutto il testo.
        private static string Accorcia(string s, int max) => s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
