// ReportRiserva.cs
// In questo file costruisco un report usando solo i dati, senza il modello AI.
// Lo uso quando il modello non risponde bene due volte o quando non ci sono risposte valutate:
// lo studente riceve comunque un feedback corretto, anche se meno ricco. Deve sempre superare ControlliReport.

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione
{
    public static class ReportRiserva
    {
        // Limito ogni testo per restare sotto la lunghezza massima del report anche con motivazioni molto lunghe.
        private const int MaxTesto = 200;
        private static readonly Regex VotiNelTesto = new Regex(@"\d+\s*(?:/|su)\s*10\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static Report Costruisci(IReadOnlyList<Turno> turni, IReadOnlyList<ValutazioneTurno> valutazioni, EsitoVoto esito, Rubrica rubrica, string forma = "neutra")
        {
            var criteri = rubrica.Criteri.ToDictionary(c => c.Id);
            var turniEsistenti = new HashSet<string>(turni.Select(t => t.Id));

            // Raccolgo solo i punteggi validi (stessa regola del calcolo del voto) di turni che esistono davvero.
            var punteggi = valutazioni
                .Where(v => v.Stato == StatoValutazione.Valutato && turniEsistenti.Contains(v.TurnoId))
                .SelectMany(v => v.Punteggi.Where(p => CalcolatoreVoto.PunteggioValido(p, rubrica)).Select(p => (Turno: v.TurnoId, P: p)))
                .ToList();

            var quanti = esito.Parziale ? 1 : 3;

            // Punti di forza: i punteggi più alti, un criterio diverso per punto quando possibile (così il report non si ripete).
            // L'ordinamento è stabile: a parità vince il turno che viene prima.
            var forze = PiuVari(punteggi.OrderByDescending(x => x.P.Punteggio), quanti, new HashSet<string>());

            // Passi per migliorare: i punteggi più bassi, evitando prima i criteri già usati tra i punti di forza
            // (altrimenti lo stesso criterio sarebbe sia "funziona" sia "da migliorare") e poi i punti già usati.
            var usati = new HashSet<string>(forze.Select(x => x.P.Criterio));
            var restanti = punteggi.Except(forze).ToList();
            var passi = PiuVari((restanti.Count >= quanti ? restanti : punteggi).OrderBy(x => x.P.Punteggio), quanti, usati);

            return new Report
            {
                Voto = esito.Voto,
                Livello = esito.Livello,
                FraseVoto = esito.Voto is int v
                    ? $"Ho ascoltato le tue risposte: il voto è {v}/10, livello {esito.Livello}. Qui sotto ti dico cosa funziona già e i passi che ti consiglio per migliorare."
                    : "Il colloquio è stato troppo breve per darti un voto: mi servono almeno 3 risposte valutate. Riprova quando vuoi, ti aspetto.",
                PuntiForza = forze.Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = Testo(criteri[x.P.Criterio], x.P),
                    // Con un punteggio basso non scrivo "continua così": sarebbe in contraddizione con i dati.
                    Consiglio = x.P.Punteggio >= 3 ? ConsiglioForza(x.P.Criterio) : "Parti da qui: è la base su cui costruire."
                }).ToList(),
                Miglioramenti = passi.Select(x => new PuntoReport
                {
                    TurnoId = x.Turno,
                    Testo = Testo(criteri[x.P.Criterio], x.P),
                    Consiglio = ConsiglioPerSalire(criteri[x.P.Criterio], x.P.Punteggio!.Value)
                }).ToList(),
                Sintesi = Sintesi(esito, punteggi.Select(x => x.P).ToList(), criteri),
                Incoraggiamento = Incoraggiamento(esito, forma),
                ProssimiPassi = { "Ti consiglio di rileggere le tue risposte nel riepilogo e di riprovare le domande più difficili." },
                Parziale = esito.Parziale,
                DiRiserva = true
            };
        }

        // Il testo di un punto: nome del criterio e motivazione, senza eventuali voti scritti dal modello e accorciato.
        private static string Testo(Criterio c, PunteggioCriterio p) =>
            Accorcia($"{c.Nome}: {VotiNelTesto.Replace(p.Motivazione, "").Trim()}".Trim().TrimEnd(':'));

        // La sintesi di riserva: una frase sul livello e una che indica il criterio più forte e quello su cui lavorare,
        // calcolati dalle medie. Niente voto in cifre (è già scritto sopra) e forme senza genere grammaticale.
        private static string Sintesi(EsitoVoto esito, List<PunteggioCriterio> punteggi, Dictionary<string, Criterio> criteri)
        {
            if (esito.Parziale || punteggi.Count == 0)
                return "Le risposte valutate erano poche per un giudizio completo. Riprova con risposte un po' più ricche di esempi.";
            var medie = punteggi.GroupBy(p => p.Criterio).Select(g => (Nome: criteri[g.Key].Nome.ToLowerInvariant(), Media: g.Average(p => p.Punteggio!.Value))).OrderByDescending(x => x.Media).ToList();
            var inizio = esito.Livello switch
            {
                "pronto" => "Un colloquio solido, con risposte chiare e concrete.",
                "quasi pronto" => "Hai buone basi e manca poco per un colloquio convincente.",
                _ => "È un buon punto di partenza per allenarti."
            };
            return medie.Count > 1 && medie[0].Media > medie[^1].Media
                ? $"{inizio} Il punto più forte è {medie[0].Nome}; quello su cui lavorare è {medie[^1].Nome}. Nel riepilogo trovi i consigli domanda per domanda."
                : $"{inizio} Per salire, porta esempi concreti presi dai tuoi progetti e spiega cosa hai fatto tu.";
        }

        // Incoraggiamento di riserva: una frase per fascia di risultato, nella forma grammaticale scelta dallo studente.
        // Tono: sincero e costruttivo; evito "pronto/pronta" per non confondermi con i nomi dei livelli.
        public static string Incoraggiamento(EsitoVoto esito, string forma)
        {
            string F(string m, string f, string n) => forma == "maschile" ? m : forma == "femminile" ? f : n;
            if (esito.Parziale || esito.Voto is null)
                return "Grazie per averci provato: la prossima volta prenditi qualche secondo in più per ogni risposta e vedrai la differenza.";
            return esito.Voto >= 8
                ? F("Bravo, ottimo lavoro: porta la stessa calma e gli stessi esempi al colloquio vero.", "Brava, ottimo lavoro: porta la stessa calma e gli stessi esempi al colloquio vero.", "Ottimo lavoro: porta la stessa calma e gli stessi esempi al colloquio vero.")
                : esito.Voto >= 6
                ? F("Bravo, la strada è quella giusta: con qualche esempio in più farai la differenza.", "Brava, la strada è quella giusta: con qualche esempio in più farai la differenza.", "Ben fatto, la strada è quella giusta: con qualche esempio in più farai la differenza.")
                : F("Non scoraggiarti: ogni prova ti rende più sicuro, e hai già le basi da cui partire.", "Non scoraggiarti: ogni prova ti rende più sicura, e hai già le basi da cui partire.", "Non scoraggiarti: ogni prova aggiunge sicurezza, e hai già le basi da cui partire.");
        }

        // Scelgo prima un punto per ciascun criterio non ancora usato; se non bastano, completo con gli altri nell'ordine dato.
        private static List<(string Turno, PunteggioCriterio P)> PiuVari(IEnumerable<(string Turno, PunteggioCriterio P)> ordinati, int quanti, HashSet<string> evita)
        {
            var lista = ordinati.ToList();
            var scelti = new List<(string Turno, PunteggioCriterio P)>();
            var visti = new HashSet<string>(evita);
            // Primo giro: un punto per criterio nuovo. Secondo giro: riempio i posti rimasti.
            foreach (var x in lista) if (scelti.Count < quanti && visti.Add(x.P.Criterio)) scelti.Add(x);
            foreach (var x in lista) if (scelti.Count < quanti && !scelti.Contains(x)) scelti.Add(x);
            return scelti;
        }

        // Un riscontro diverso per ogni criterio: ripetere la stessa frase tre volte suonerebbe automatico.
        private static string ConsiglioForza(string criterio) => criterio switch
        {
            "chiarezza_struttura" => "La risposta era facile da seguire: mantieni questo ordine anche nelle prossime.",
            "pertinenza" => "Hai risposto proprio a quello che ti era stato chiesto: è ciò che un recruiter apprezza.",
            "motivazione_interesse" => "Si sente che ti interessa: tienilo come punto di forza nei colloqui veri.",
            "consapevolezza_se" => "Parli di te con esempi concreti: continua così.",
            "ragionamento_tecnico" => "Hai spiegato i passaggi tecnici: è la base per affrontare domande più difficili.",
            _ => "Ho apprezzato questo punto: continua così, è un punto su cui puoi contare."
        };

        // Il consiglio per salire è un'azione pratica per quel criterio: "prova a fare questo", non la descrizione di un livello.
        // Al livello massimo do comunque un passo concreto, perché questa è la sezione "passi per migliorare".
        private static string ConsiglioPerSalire(Criterio c, int punteggio) => Accorcia(punteggio >= 4
            ? "Prova ad aggiungere un risultato concreto o un numero che lo dimostri."
            : c.Id switch
            {
                "chiarezza_struttura" => "Prova a seguire questo ordine: la situazione, cosa hai fatto tu, il risultato.",
                "pertinenza" => "Prima di rispondere, ripensa a cosa ti è stato chiesto e resta su quel punto.",
                "motivazione_interesse" => "Collega la tua scelta a un'esperienza vera e al ruolo per cui ti candidi.",
                "consapevolezza_se" => "Racconta un tuo punto forte o un limite con un esempio concreto di quando è successo.",
                "ragionamento_tecnico" => "Spiega i passaggi che hai fatto e perché, chiudendo con un risultato o un numero.",
                _ => "Prova ad aggiungere un esempio concreto."
            });

        private static string Accorcia(string s) => s.Length <= MaxTesto ? s : s.Substring(0, MaxTesto - 1) + "…";
    }
}
