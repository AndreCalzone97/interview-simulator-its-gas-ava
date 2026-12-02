// OnboardingController.cs
// In questo file collego la schermata iniziale (Onboarding.uxml) alla libreria di valutazione: elenco dei profili
// salvati, dati dello studente, lettura del CV, paure e obiettivo, consenso. Alla fine controllo il profilo con
// ValidatoreProfilo, lo salvo e avviso chi gestisce il colloquio con l'evento ProfiloPronto.
// È una base da completare con il team AVA: la scelta del file PDF dipende dalla piattaforma, quindi la lascio
// come funzione da collegare (ScegliPdf) invece di legarmi a un plugin preciso.

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using UnityEngine;
using UnityEngine.UIElements;

namespace InterviewSimulator.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class OnboardingController : MonoBehaviour
    {
        /// <summary>Lanciato quando il profilo è valido e salvato: da qui parte il colloquio.</summary>
        public event Action<Profilo>? ProfiloPronto;

        /// <summary>Da collegare (team AVA): apre la scelta del file e restituisce i byte del PDF, o null se annullato.</summary>
        public Func<Task<byte[]?>>? ScegliPdf;

        // Le stesse liste fisse di Profilo, nello stesso ordine delle scelte scritte nell'UXML.
        private static readonly string[] Forme = { "maschile", "femminile", "neutra" };
        private static readonly string[] Obiettivi = { "gestire_ansia", "raccontare_progetti", "colloquio_reale" };

        private ConfigValutazione _config = null!;
        private ArchivioProfili _archivio = null!;
        private IReadOnlyList<VoceArchivio> _profiliSalvati = Array.Empty<VoceArchivio>();
        private DatiCv? _cvLetto;
        private VisualElement _root = null!;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            // Config e prompt stanno in StreamingAssets, così si possono aggiornare senza ricompilare il gioco.
            _config = CaricatoreConfig.Carica(Path.Combine(Application.streamingAssetsPath, "valutazione", "config"));
            _archivio = new ArchivioProfili(Path.Combine(Application.persistentDataPath, "profili"));

            Q<DropdownField>("corsoDropdown").choices = _config.Corsi.Select(c => c.Nome).ToList();
            AggiornaProfiliSalvati();

            Q<Button>("usaProfiloButton").clicked += UsaProfiloSalvato;
            Q<Button>("eliminaProfiloButton").clicked += EliminaProfiloSalvato;
            Q<Button>("caricaCvButton").clicked += () => _ = CaricaCvAsync();
            Q<Button>("iniziaButton").clicked += Inizia;
        }

        private T Q<T>(string nome) where T : VisualElement => _root.Q<T>(nome);

        private void AggiornaProfiliSalvati()
        {
            _profiliSalvati = _archivio.Elenco();
            var tendina = Q<DropdownField>("profiloSalvatoDropdown");
            tendina.choices = _profiliSalvati.Select(v => $"{v.NomeVisibile} · {NomeCorso(v.Corso)}").ToList();
            tendina.index = _profiliSalvati.Count > 0 ? 0 : -1;
            // Se non ci sono profili salvati nascondo il pannello: allo studente nuovo non serve.
            Q<VisualElement>("pannelloProfiliSalvati").EnableInClassList("nascosto", _profiliSalvati.Count == 0);
        }

        private string NomeCorso(string id) => _config.Corsi.FirstOrDefault(c => c.Id == id)?.Nome ?? id;

        private void UsaProfiloSalvato()
        {
            var indice = Q<DropdownField>("profiloSalvatoDropdown").index;
            if (indice < 0) return;
            var profilo = _archivio.Carica(_profiliSalvati[indice].File);
            if (profilo is null) { MostraErrori(new[] { "Non riesco a leggere questo profilo: creane uno nuovo." }); return; }
            Concludi(profilo);
        }

        private void EliminaProfiloSalvato()
        {
            var indice = Q<DropdownField>("profiloSalvatoDropdown").index;
            if (indice < 0) return;
            _archivio.Elimina(_profiliSalvati[indice].File);
            AggiornaProfiliSalvati();
        }

        // Uso un metodo asincrono: la lettura del CV passa per Gemini e non deve bloccare la schermata.
        // Dopo "await" Unity riporta il codice sul thread principale, quindi posso aggiornare l'interfaccia.
        private async Task CaricaCvAsync()
        {
            var stato = Q<Label>("statoCvLabel");
            if (ScegliPdf is null) { stato.text = "Selettore file non ancora collegato: usa i campi qui sotto."; return; }
            try
            {
                var pdf = await ScegliPdf();
                if (pdf is null) return;
                stato.text = "Sto leggendo il CV...";
                var client = FabbricaClient.DaConfig(_config.Modello);
                var prompt = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "valutazione", "prompts", "estrazione-cv.md"));
                _cvLetto = await new EstrattoreCv(client, prompt).EstraiAsync(pdf, new[] { Q<TextField>("nomeField").value });
            }
            catch (Exception e)
            {
                // Senza chiave o senza rete non mi fermo: lo studente può scrivere i dati a mano.
                Debug.LogWarning("Lettura del CV non riuscita: " + e.GetType().Name);
                _cvLetto = null;
            }

            if (_cvLetto is null)
            {
                stato.text = "Non sono riuscito a leggere il CV: scrivi tre righe qui sotto.";
                Q<Foldout>("campiManualiFoldout").value = true;
                return;
            }
            stato.text = "CV letto.";
            MostraCv(_cvLetto);
        }

        private void MostraCv(DatiCv cv)
        {
            var elenco = Q<VisualElement>("cvElenco");
            elenco.Clear();
            // Mostro le quattro liste con un ciclo: ogni voce diventa una riga di testo da controllare.
            foreach (var (titolo, voci) in new[] { ("Competenze", cv.Competenze), ("Esperienze", cv.Esperienze), ("Progetti", cv.Progetti), ("Formazione", cv.Formazione) })
            {
                if (voci.Count == 0) continue;
                var etichetta = new Label(titolo);
                etichetta.AddToClassList("testo");
                elenco.Add(etichetta);
                foreach (var v in voci)
                {
                    var riga = new Label("• " + v);
                    riga.AddToClassList("elenco-cv-voce");
                    elenco.Add(riga);
                }
            }
            Q<Toggle>("confermaCvToggle").value = false;
            Q<VisualElement>("cvDati").RemoveFromClassList("nascosto");
        }

        private void Inizia()
        {
            var profilo = DaSchermata();
            var errori = ValidatoreProfilo.Verifica(profilo, _config);
            if (errori.Count > 0) { MostraErrori(errori); return; }
            _archivio.Salva(profilo);
            Concludi(profilo);
        }

        // Leggo tutti i campi della schermata e costruisco il profilo; i controlli li fa ValidatoreProfilo, non questa classe.
        private Profilo DaSchermata()
        {
            var corsoIndice = Q<DropdownField>("corsoDropdown").index;
            var paure = new List<string>();
            if (Q<Toggle>("pauraAnsiaToggle").value) paure.Add("ansia_blocco");
            if (Q<Toggle>("pauraTecnicheToggle").value) paure.Add("domande_tecniche");
            if (Q<Toggle>("pauraParlareToggle").value) paure.Add("parlare_di_se");
            if (Q<Toggle>("pauraScomodeToggle").value) paure.Add("domande_scomode");

            DatiCv? cv = null;
            if (_cvLetto != null)
            {
                _cvLetto.Confermati = Q<Toggle>("confermaCvToggle").value;
                cv = _cvLetto;
            }
            else
            {
                var competenze = Q<TextField>("competenzeField").value;
                var progetto = Q<TextField>("progettoField").value;
                var esperienza = Q<TextField>("esperienzaField").value;
                if (!string.IsNullOrWhiteSpace(competenze + progetto + esperienza))
                    cv = EstrattoreCv.DaCampiManuali(competenze, progetto, esperienza);
            }

            return new Profilo
            {
                Nome = Q<TextField>("nomeField").value.Trim(),
                InizialeCognome = Q<TextField>("inizialeField").value.Trim(),
                CorsoId = corsoIndice >= 0 ? _config.Corsi[corsoIndice].Id : "",
                Forma = Forme[Math.Max(0, Q<RadioButtonGroup>("formaGroup").value)],
                Livello = Profilo.LivelliValidi[Math.Max(0, Q<RadioButtonGroup>("livelloGroup").value)],
                Cv = cv,
                Paure = paure,
                PauraLibera = VuotoANull(Q<TextField>("pauraLiberaField").value),
                Obiettivo = Q<RadioButtonGroup>("obiettivoGroup").value >= 0 ? Obiettivi[Q<RadioButtonGroup>("obiettivoGroup").value] : null,
                ObiettivoLibero = VuotoANull(Q<TextField>("obiettivoLiberoField").value),
                Consenso = Q<Toggle>("consensoToggle").value
            };
        }

        private static string? VuotoANull(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private void MostraErrori(IEnumerable<string> errori)
        {
            var etichetta = Q<Label>("erroriLabel");
            etichetta.text = string.Join("\n", errori);
            etichetta.RemoveFromClassList("nascosto");
        }

        private void Concludi(Profilo profilo)
        {
            Q<Label>("erroriLabel").AddToClassList("nascosto");
            ProfiloPronto?.Invoke(profilo);
        }
    }
}
