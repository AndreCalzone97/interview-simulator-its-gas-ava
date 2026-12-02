// ReportController.cs
// In questo file mostro il report finale (Report.uxml): voto, livello, punti di forza, passi per migliorare,
// collegamento con l'obiettivo e domande con le risposte. I pulsanti salvano il riepilogo in TXT, Word o PDF
// usando gli stessi blocchi del riepilogo della libreria, così i tre file dicono esattamente le stesse cose.
// Chi gestisce il colloquio chiama Mostra(...) con il risultato di SessioneValutazione.

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using UnityEngine;
using UnityEngine.UIElements;

namespace InterviewSimulator.UI
{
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
            _root.Q<Button>("scaricaTxtButton").clicked += () => Salva("txt", Encoding.UTF8.GetBytes(_testo));
            _root.Q<Button>("scaricaDocxButton").clicked += () => Salva("docx", EsportaDocx.Crea(_blocchi));
            _root.Q<Button>("scaricaPdfButton").clicked += () => Salva("pdf", EsportaPdf.Crea(_blocchi,
                FontPdf.DaCartella(Path.Combine(Application.streamingAssetsPath, "valutazione", "fonts"))));
            _root.Q<Button>("nuovoColloquioButton").clicked += () => NuovoColloquio?.Invoke();
        }

        public void Mostra(RisultatoSessione risultato, IReadOnlyList<Turno> turni)
        {
            var r = risultato.Report;
            _blocchi = Riepilogo.Blocchi(turni, risultato.Valutazioni, r);
            _testo = risultato.Riepilogo;

            _root.Q<Label>("votoLabel").text = r.Voto is int v ? $"{v}/10" : "–";
            var livello = _root.Q<Label>("livelloLabel");
            livello.text = r.Livello ?? "senza voto";
            // Il colore del livello lo decide l'USS: qui scelgo solo la classe giusta.
            livello.EnableInClassList("livello--pronto", r.Livello == "pronto");
            livello.EnableInClassList("livello--quasi-pronto", r.Livello == "quasi pronto");
            livello.EnableInClassList("livello--da-preparare", r.Livello == "da preparare");
            _root.Q<Label>("fraseVotoLabel").text = r.FraseVoto;

            var avviso = _root.Q<Label>("avvisoLabel");
            avviso.text = r.Parziale ? "Le risposte valutate erano poche: il report è parziale e non c'è un voto."
                        : r.DiRiserva ? "Il report è stato preparato dal programma a partire dai punteggi." : "";
            avviso.EnableInClassList("nascosto", avviso.text.Length == 0);

            Riempi("puntiForzaLista", r.PuntiForza);
            Riempi("miglioramentiLista", r.Miglioramenti);
            _root.Q<Label>("collegamentoObiettivoLabel").text = r.CollegamentoObiettivo;
            _root.Q<VisualElement>("pannelloObiettivo").EnableInClassList("nascosto", string.IsNullOrWhiteSpace(r.CollegamentoObiettivo));
            RiempiDomande();
        }

        // Ogni punto diventa due righe: cosa ho notato e il consiglio pratico.
        private void Riempi(string nomeLista, List<PuntoReport> punti)
        {
            var lista = _root.Q<VisualElement>(nomeLista);
            lista.Clear();
            foreach (var p in punti)
            {
                var punto = new VisualElement();
                punto.AddToClassList("punto");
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

        // Riuso i blocchi del riepilogo per le domande: stessa formulazione del file scaricato.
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
                etichetta.AddToClassList(b.Tipo == TipoBlocco.Domanda ? "domanda" : b.Tipo == TipoBlocco.Commento ? "nota" : "testo");
                lista.Add(etichetta);
            }
        }

        // Salvo nella cartella dei dati dell'applicazione e mostro dove: su PC lo studente lo ritrova facilmente.
        // Su altre piattaforme (es. WebGL o visori) il team AVA può sostituire questo metodo con un download o una condivisione.
        private void Salva(string estensione, byte[] contenuto)
        {
            var messaggio = _root.Q<Label>("messaggioLabel");
            try
            {
                var cartella = Path.Combine(Application.persistentDataPath, "riepiloghi");
                Directory.CreateDirectory(cartella);
                var percorso = Path.Combine(cartella, $"riepilogo-{DateTime.Now:yyyyMMdd-HHmm}.{estensione}");
                File.WriteAllBytes(percorso, contenuto);
                messaggio.text = "Salvato in " + percorso;
                messaggio.RemoveFromClassList("messaggio-errore");
            }
            catch (Exception e)
            {
                messaggio.text = "Non sono riuscito a salvare il file (" + e.GetType().Name + ").";
                messaggio.AddToClassList("messaggio-errore");
            }
            messaggio.RemoveFromClassList("nascosto");
        }
    }
}
