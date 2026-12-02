// GeneratoreReport.cs
// In questo file chiedo al modello AI di scrivere il report finale a partire dai dati della valutazione.
// Il modello scrive le parole; voto e livello li metto io dal calcolo, e poi controllo il risultato con ControlliReport.
// Se il report non supera i controlli per due volte, uso il report di riserva costruito solo dai dati.

using System.Collections.Generic;
using System.Linq;
using System.Text;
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

        public GeneratoreReport(IModelClient client, string promptSistema)
        {
            _client = client;
            _promptSistema = promptSistema;
        }

        public async Task<Report> GeneraAsync(Profilo profilo, IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni,
            EsitoVoto esito, Rubrica rubrica, CancellationToken ct = default)
        {
            // Senza nessuna risposta valutata non c'è nulla da far scrivere al modello: uso subito il report di riserva.
            if (esito.RisposteValutate == 0)
                return ReportRiserva.Costruisci(turni, valutazioni, esito, rubrica);

            var messaggio = CostruisciMessaggio(profilo, turni, valutazioni, esito, rubrica);
            for (var tentativo = 1; tentativo <= 2; tentativo++)
            {
                var testo = await _client.InviaAsync(new RichiestaModello
                {
                    Sistema = _promptSistema,
                    Messaggio = tentativo == 1 ? messaggio : messaggio + "\n\nAttenzione: il report precedente non rispettava le regole. Rispetta numero dei punti, turni esistenti e voto indicato.",
                }, ct).ConfigureAwait(false);

                var json = EstrattoreJson.PrimoOggetto(testo);
                if (json is null) continue;

                // Ricostruisco il report dai campi del JSON. Voto e livello li prendo dal calcolo, anche se il modello ne scrive altri.
                var report = DaJson(json, esito);
                if (ControlliReport.Verifica(report, turni, esito).Count == 0)
                    return report;
            }
            return ReportRiserva.Costruisci(turni, valutazioni, esito, rubrica);
        }

        // Preparo per il modello tutto ciò che serve, in forma compatta: profilo, esito e, per ogni turno, punteggi e motivazioni.
        private static string CostruisciMessaggio(Profilo profilo, IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, EsitoVoto esito, Rubrica rubrica)
        {
            var nomi = rubrica.Criteri.ToDictionary(c => c.Id, c => c.Nome);
            var sb = new StringBuilder();
            sb.AppendLine($"Corso: {profilo.CorsoId}. Paure indicate: {string.Join(", ", profilo.Paure)} {profilo.PauraLibera}. Obiettivo: {profilo.Obiettivo} {profilo.ObiettivoLibero}.");
            sb.AppendLine(esito.Voto is int v
                ? $"Voto calcolato: {v}/10, livello: {esito.Livello}. Usa esattamente questi valori."
                : $"Report parziale: solo {esito.RisposteValutate} risposte valutate, nessun voto. Bastano 1 punto di forza e 1 passo per migliorare.");
            sb.AppendLine();
            foreach (var t in turni)
            {
                var val = valutazioni.FirstOrDefault(x => x.TurnoId == t.Id);
                sb.AppendLine($"[{t.Id}] Domanda: {t.Domanda}");
                sb.AppendLine($"Risposta: {Accorcia(t.Risposta, 400)}");
                if (val is null || val.Stato != StatoValutazione.Valutato)
                {
                    sb.AppendLine($"Non valutata: {val?.Motivo ?? "nessuna valutazione"}");
                    continue;
                }
                foreach (var p in val.Punteggi.Where(p => p.Punteggio is int))
                    sb.AppendLine($"- {nomi.GetValueOrDefault(p.Criterio, p.Criterio)}: {p.Punteggio}/4. Prova: \"{p.Evidenza}\". {p.Motivazione}");
            }
            return sb.ToString();
        }

        private static Report DaJson(JObject j, EsitoVoto esito) => new Report
        {
            Voto = esito.Voto,
            Livello = esito.Livello,
            Parziale = esito.Parziale,
            FraseVoto = (string?)j["frase_voto"] ?? "",
            CollegamentoObiettivo = (string?)j["collegamento_obiettivo"] ?? "",
            GiudiziCriteri = (j["giudizi_criteri"] as JArray)?.OfType<JObject>()
                .Select(g => new GiudizioCriterio { Criterio = (string?)g["criterio"] ?? "", Giudizio = (string?)g["giudizio"] ?? "" }).ToList()
                ?? new List<GiudizioCriterio>(),
            PuntiForza = Punti(j["punti_forza"]),
            Miglioramenti = Punti(j["miglioramenti"]),
            ProssimiPassi = (j["prossimi_passi"] as JArray)?.Select(x => (string?)x ?? "").Where(s => s.Length > 0).ToList() ?? new List<string>()
        };

        private static List<PuntoReport> Punti(JToken? token) =>
            (token as JArray)?.OfType<JObject>().Select(p => new PuntoReport
            {
                TurnoId = (string?)p["turno_id"] ?? "",
                Testo = (string?)p["testo"] ?? "",
                Consiglio = (string?)p["consiglio"] ?? ""
            }).ToList() ?? new List<PuntoReport>();

        // Accorcio le risposte molto lunghe nel messaggio: il modello ha già punteggi e prove, non serve tutto il testo.
        private static string Accorcia(string s, int max) => s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
