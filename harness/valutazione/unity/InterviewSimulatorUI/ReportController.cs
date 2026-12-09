// ReportController.cs
// In questo file mostro il report finale (Report.uxml): voto, livello, punti di forza, passi per migliorare (ognuno con
// la domanda a cui si riferisce), collegamento con l'obiettivo e domande con le risposte. I pulsanti salvano il
// riepilogo come testo, Word o PDF usando gli stessi blocchi del riepilogo della libreria, così i tre file dicono le
// stesse cose. Chi gestisce il colloquio chiama Mostra(...) con il risultato di SessioneValutazione.

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using UnityEngine;
using UnityEngine.UIElements;

namespace InterviewSimulator.UI
{
    // Parto dopo UIDocument, così trovo già pronta la schermata quando aggancio i pulsanti.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class ReportController : MonoBehaviour
    {
        /// <summary>Lanciato quando lo studente vuole ripartire con un nuovo colloquio.</summary>
        public event Action? NuovoColloquio;

        private VisualElement _root = null!;
        private List<Blocco> _blocchi = new List<Blocco>();
        private string _testo = "";

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.Q<Button>("scaricaTxtButton").clicked += SalvaTesto;
            _root.Q<Button>("scaricaDocxButton").clicked += SalvaWord;
            _root.Q<Button>("scaricaPdfButton").clicked += SalvaPdf;
            _root.Q<Button>("nuovoColloquioButton").clicked += Ricomincia;
        }

        // Sgancio i gestori: se la schermata viene riattivata non salvo due volte lo stesso file.
        private void OnDisable()
        {
            if (_root is null) return;
            _root.Q<Button>("scaricaTxtButton").clicked -= SalvaTesto;
            _root.Q<Button>("scaricaDocxButton").clicked -= SalvaWord;
            _root.Q<Button>("scaricaPdfButton").clicked -= SalvaPdf;
            _root.Q<Button>("nuovoColloquioButton").clicked -= Ricomincia;
        }

        private void SalvaTesto() => Salva("txt", Encoding.UTF8.GetBytes(_testo));
        private void SalvaWord() => Salva("docx", EsportaDocx.Crea(_blocchi));
        private void SalvaPdf() => Salva("pdf", EsportaPdf.Crea(_blocchi,
            FontPdf.DaCartella(Path.Combine(Application.streamingAssetsPath, "valutazione", "fonts"))));
        private void Ricomincia() => NuovoColloquio?.Invoke();

        public void Mostra(RisultatoSessione risultato, IReadOnlyList<Turno> turni)
        {
            var r = risultato.Report;
            _blocchi = Riepilogo.Blocchi(turni, risultato.Valutazioni, r);
            _testo = risultato.Riepilogo;

            _root.Q<Label>("votoLabel").text = r.Voto is int v ? $"{v}/10" : "–";
            var livello = _root.Q<Label>("livelloLabel");
            livello.text = string.IsNullOrEmpty(r.Livello) ? "" : char.ToUpperInvariant(r.Livello![0]) + r.Livello.Substring(1);
            livello.EnableInClassList("nascosto", livello.text.Length == 0);
            // Il colore del livello lo decide l'USS: qui scelgo solo la classe giusta.
            livello.EnableInClassList("livello--pronto", r.Livello == "pronto");
            livello.EnableInClassList("livello--quasi-pronto", r.Livello == "quasi pronto");
            livello.EnableInClassList("livello--da-preparare", r.Livello == "da preparare");
            _root.Q<Label>("fraseVotoLabel").text = r.FraseVoto;

            var avviso = _root.Q<Label>("avvisoLabel");
            avviso.text = r.Parziale ? "Le risposte valutate erano poche: per questo non c'è un voto, solo qualche indicazione."
                        : r.DiRiserva ? "Questo riepilogo è più breve del solito: l'AI non era disponibile, quindi è stato creato dai punteggi." : "";
            avviso.EnableInClassList("nascosto", avviso.text.Length == 0);

            Riempi("puntiForzaLista", r.PuntiForza, turni);
            Riempi("miglioramentiLista", r.Miglioramenti, turni);
            _root.Q<Label>("collegamentoObiettivoLabel").text = r.CollegamentoObiettivo;
            _root.Q<VisualElement>("pannelloObiettivo").EnableInClassList("nascosto", string.IsNullOrWhiteSpace(r.CollegamentoObiettivo));
            RiempiDomande();
            _root.Q<Label>("messaggioLabel").AddToClassList("nascosto");
            _root.Q<ScrollView>("scorrimento").Focus();
        }

        // Ogni punto diventa tre righe: a quale domanda si riferisce, cosa ho notato e il consiglio pratico.
        private void Riempi(string nomeLista, List<PuntoReport> punti, IReadOnlyList<Turno> turni)
        {
            var lista = _root.Q<VisualElement>(nomeLista);
            lista.Clear();
            foreach (var p in punti)
            {
                var punto = new VisualElement();
                punto.AddToClassList("punto");
                var indice = turni.ToList().FindIndex(t => t.Id == p.TurnoId);
                if (indice >= 0)
                {
                    var domanda = turni[indice].Domanda ?? "";
                    var riferimento = new Label($"Domanda {indice + 1} – {(domanda.Length > 60 ? domanda.Substring(0, 60) + "…" : domanda)}");
                    riferimento.AddToClassList("punto-domanda");
                    punto.Add(riferimento);
                }
                var testo = new Label(p.Testo);
                testo.AddToClassList("punto-testo");
                punto.Add(testo);
                if (p.Consiglio.Length > 0)
                {
                    var consiglio = new Label(p.Consiglio);
                    consiglio.AddToClassList("punto-consiglio");
                    punto.Add(consiglio);
                }
                lista.Add(punto);
            }
        }

        // Riuso i blocchi del riepilogo per le domande: stessa formulazione del file salvato.
        private void RiempiDomande()
        {
            var lista = _root.Q<VisualElement>("domandeLista");
            lista.Clear();
            var dopoDomande = false;
            foreach (var b in _blocchi)
            {
                if (b.Tipo == TipoBlocco.Domanda) dopoDomande = true;
                if (!dopoDomande) continue;
                var etichetta = new Label(b.Testo);
                etichetta.AddToClassList(b.Tipo == TipoBlocco.Domanda ? "domanda" : b.Tipo == TipoBlocco.Commento ? "punto-consiglio" : "testo");
                lista.Add(etichetta);
            }
        }

        // Salvo nella cartella dei dati dell'applicazione e mostro solo il nome del file: il percorso completo non aiuta.
        // Su altre piattaforme (es. WebGL o visori) il team AVA può sostituire questo metodo con un download o una condivisione.
        private void Salva(string estensione, byte[] contenuto)
        {
            var messaggio = _root.Q<Label>("messaggioLabel");
            try
            {
                var cartella = Path.Combine(Application.persistentDataPath, "riepiloghi");
                Directory.CreateDirectory(cartella);
                var nome = $"riepilogo-{DateTime.Now:yyyyMMdd-HHmm}.{estensione}";
                File.WriteAllBytes(Path.Combine(cartella, nome), contenuto);
                Debug.Log("Riepilogo salvato in " + cartella);
                messaggio.text = $"Riepilogo salvato ({nome}).";
                messaggio.RemoveFromClassList("messaggio-errore");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Salvataggio non riuscito: " + e.GetType().Name);
                messaggio.text = "Il file non è stato salvato. Riprova.";
                messaggio.AddToClassList("messaggio-errore");
            }
            messaggio.RemoveFromClassList("nascosto");
        }
    }
}
