// app.js — bozza del simulatore di colloquio (Ruolo C).
// Tre tappe sulla stessa pagina: preparazione, colloquio, risultato. I testi che arrivano dal server o dallo studente
// li inserisco sempre con textContent, mai come HTML, così nessun testo può diventare codice nella pagina.
{
  const $ = (id) => document.getElementById(id);
  const crea = (tag, classe, testo) => { const e = document.createElement(tag); if (classe) e.className = classe; if (testo != null) e.textContent = testo; return e; };
  const scelto = (nome) => document.querySelector(`input[name="${nome}"]:checked`)?.value ?? null;
  const imposta = (nome, valore) => document.querySelectorAll(`input[name="${nome}"]`).forEach(i => { i.checked = String(i.value) === String(valore); });
  const icona = (id) => { const s = document.createElementNS("http://www.w3.org/2000/svg", "svg"); s.setAttribute("class", "ico"); const u = document.createElementNS("http://www.w3.org/2000/svg", "use"); u.setAttribute("href", "#" + id); s.append(u); return s; };

  const stato = { config: null, cvFile: null, demo: null, id: null, turni: [] };

  async function api(metodo, url, corpo) {
    const r = await fetch(url, { method: metodo, headers: corpo ? { "Content-Type": "application/json" } : {}, body: corpo ? JSON.stringify(corpo) : undefined });
    const dati = await r.json().catch(() => ({}));
    if (!r.ok) throw Object.assign(new Error("richiesta non riuscita"), { dati });
    return dati;
  }

  // --- Tappe in alto ---
  function vaiA(tappa) {
    ["config", "colloquio", "report"].forEach((t, i, tutte) => {
      $(t).hidden = t !== tappa;
      const li = document.querySelector(`[data-tappa="${t}"]`);
      li.toggleAttribute("aria-current", t === tappa);
      if (t === tappa) li.setAttribute("aria-current", "step");
      li.classList.toggle("fatta", tutte.indexOf(t) < tutte.indexOf(tappa));
    });
    window.scrollTo({ top: 0, behavior: "smooth" });
  }

  // --- Preparazione ---
  async function avvia() {
    const c = stato.config = await api("GET", "/api/config");
    $("modalita").textContent = c.modalita === "gemini" ? `AI: ${c.modello}` : "Modalità di prova (senza AI)";

    const corso = $("corso");
    corso.append(new Option("Scegli il tuo corso", ""));
    c.corsi.forEach(x => corso.append(new Option(x.nome, x.id)));
    corso.addEventListener("change", disegnaPuntiForza);

    c.paure.forEach(p => $("paure").append(chip("paura", p.id, p.etichetta)));
    c.obiettivi.forEach(o => {
      const l = crea("label"); const i = crea("input"); i.type = "radio"; i.name = "obiettivo"; i.value = o.id;
      l.append(i, crea("span", null, o.etichetta)); $("obiettivi").append(l);
    });

    c.cvTest.forEach(cv => $("cvTest").append(new Option(`${cv.nome} · ${nomeCorso(cv.corso)} · ${cv.eta} anni`, cv.file)));
    $("cvTest").addEventListener("change", () => { stato.cvFile = $("cvTest").value; anteprima(stato.cvFile); });

    c.profiliDemo.forEach(p => {
      const b = crea("button", "profilo-demo"); b.type = "button"; b.setAttribute("aria-pressed", "false");
      b.append(crea("strong", null, `${p.nome} ${p.iniziale}.`), crea("span", null, `${nomeCorso(p.corso_id)} · ${p.anno}° anno`));
      b.addEventListener("click", () => usaDemo(p, b));
      $("profiliDemo").append(b);
    });

    document.querySelectorAll('input[name="partenza"]').forEach(i => i.addEventListener("change", cambiaPartenza));
    $("inizia").addEventListener("click", inizia);
    disegnaPuntiForza();
  }

  const nomeCorso = (id) => stato.config.corsi.find(c => c.id === id)?.nome ?? id;

  function chip(gruppo, valore, etichetta) {
    const l = crea("label", "chip"); const i = crea("input"); i.type = "checkbox"; i.name = gruppo; i.value = valore;
    const s = crea("span"); s.append(icona("i-spunta"), document.createTextNode(etichetta));
    l.append(i, s); return l;
  }

  // I punti di forza dipendono dalla famiglia del corso; ne lascio scegliere al massimo maxPuntiForza.
  function disegnaPuntiForza(_, preselezionati = []) {
    const box = $("puntiForza"); const c = stato.config;
    const corso = c.corsi.find(x => x.id === $("corso").value);
    box.replaceChildren();
    if (!corso) { box.append(crea("p", "nota", "Scegli prima il corso: i punti di forza cambiano in base al corso.")); $("contaForza").textContent = ""; return; }
    (c.puntiForza[corso.famiglia] ?? []).forEach(o => box.append(chip("forza", o.id, o.etichetta)));
    box.querySelectorAll("input").forEach(i => { i.checked = preselezionati.includes(i.value); i.addEventListener("change", limitaForza); });
    limitaForza();
  }
  function limitaForza() {
    const max = stato.config.maxPuntiForza;
    const tutti = [...document.querySelectorAll('input[name="forza"]')];
    const n = tutti.filter(i => i.checked).length;
    tutti.forEach(i => { i.disabled = !i.checked && n >= max; });
    $("contaForza").textContent = `${n} di ${max}`;
  }

  function cambiaPartenza() {
    const p = scelto("partenza");
    ["demo", "cv", "nessuno"].forEach(x => { $("p-" + x).hidden = x !== p; });
    if (p === "cv") { stato.cvFile = $("cvTest").value || stato.config.cvTest[0]?.file; $("cvTest").value = stato.cvFile; anteprima(stato.cvFile); }
    else if (p === "demo") { stato.cvFile = stato.demo?.cv ?? null; stato.cvFile ? anteprima(stato.cvFile) : ($("anteprimaCv").hidden = true); }
    else { stato.cvFile = null; $("anteprimaCv").hidden = true; }
  }

  function usaDemo(p, bottone) {
    stato.demo = p; stato.cvFile = p.cv;
    document.querySelectorAll(".profilo-demo").forEach(b => b.setAttribute("aria-pressed", String(b === bottone)));
    $("nome").value = p.nome; $("iniziale").value = p.iniziale; $("corso").value = p.corso_id;
    imposta("anno", p.anno); imposta("forma", p.forma); imposta("livello", p.livello); imposta("obiettivo", p.obiettivo);
    document.querySelectorAll('input[name="paura"]').forEach(i => { i.checked = p.paure.includes(i.value); });
    disegnaPuntiForza(null, p.punti_forza);
    $("consenso").checked = true;
    anteprima(p.cv);
  }

  // Mostro il CV di test per intero: lo studente lo legge prima di usarlo, come farebbe con il proprio.
  async function anteprima(file) {
    const box = $("anteprimaCv");
    if (!file) { box.hidden = true; return; }
    const cv = await api("GET", "/api/cv-test/" + encodeURIComponent(file));
    const testa = crea("header"); testa.append(crea("h3", null, `${cv.nome} ${cv.cognome}`), crea("span", "nota", `${cv.eta} anni · ${nomeCorso(cv.corso)}`));
    const dl = crea("dl");
    [["Formazione", cv.formazione], ["Esperienze", cv.esperienze], ["Progetti", cv.progetti]].forEach(([t, voci]) => {
      const ul = crea("ul"); voci.forEach(v => ul.append(crea("li", null, v)));
      const dd = crea("dd"); dd.append(ul); dl.append(crea("dt", null, t), dd);
    });
    dl.append(crea("dt", null, "Competenze"), crea("dd", null, cv.competenze.join(", ")));
    box.replaceChildren(testa, crea("p", "nota", cv.nota), dl);
    box.hidden = false;
  }

  async function inizia() {
    const p = scelto("partenza");
    const corpo = {
      nome: $("nome").value, iniziale: $("iniziale").value, corsoId: $("corso").value,
      anno: scelto("anno") ? Number(scelto("anno")) : null, forma: scelto("forma") ?? "", livello: scelto("livello") ?? "",
      puntiForza: [...document.querySelectorAll('input[name="forza"]:checked')].map(i => i.value),
      paure: [...document.querySelectorAll('input[name="paura"]:checked')].map(i => i.value),
      pauraLibera: $("pauraLibera").value, obiettivo: scelto("obiettivo"), obiettivoLibero: $("obiettivoLibero").value,
      cvTest: p === "nessuno" ? null : stato.cvFile,
      competenze: p === "nessuno" ? $("competenze").value : null, progetto: p === "nessuno" ? $("progetto").value : null, esperienza: p === "nessuno" ? $("esperienza").value : null,
      consenso: $("consenso").checked, domande: Number(scelto("durata") ?? 6)
    };
    const bottone = $("inizia"); bottone.disabled = true; bottone.textContent = "Preparo il colloquio…";
    $("erroriConfig").hidden = true;
    try {
      const r = await api("POST", "/api/colloquio", corpo);
      stato.id = r.id; stato.totale = r.totale;
      const corso = stato.config.corsi.find(x => x.id === corpo.corsoId);
      $("ruoloRecruiter").textContent = `Colloquio per ${corso.posizione}`;
      $("messaggi").replaceChildren();
      vaiA("colloquio");
      messaggio("da-recruiter", r.saluto);
      nuovaDomanda(r.domanda, r.indice, r.totale);
    } catch (e) {
      const box = $("erroriConfig"); const ul = crea("ul");
      (e.dati?.errori ?? ["Il simulatore non risponde. Controlla che il programma sia ancora aperto."]).forEach(x => ul.append(crea("li", null, x)));
      box.replaceChildren(crea("span", null, "Prima di iniziare, sistema questi punti:"), ul); box.hidden = false;
      box.scrollIntoView({ behavior: "smooth", block: "center" });
    } finally { bottone.disabled = false; bottone.textContent = "Inizia il colloquio"; }
  }

  // --- Colloquio ---
  function messaggio(chi, testo) {
    const li = crea("li", "msg " + chi);
    li.append(crea("span", "chi", chi.startsWith("da-recruiter") ? "Recruiter" : "Tu"), document.createTextNode(testo));
    $("messaggi").append(li); li.scrollIntoView({ behavior: "smooth", block: "end" });
    return li;
  }

  function nuovaDomanda(testo, indice, totale) {
    messaggio("da-recruiter", testo);
    $("contatore").textContent = `Domanda ${indice} di ${totale}`;
    const p = $("pallini"); p.replaceChildren();
    for (let i = 1; i <= totale; i++) p.append(crea("i", i < indice ? "fatto" : i === indice ? "ora" : ""));
    leggi(testo);
    $("risposta").focus();
  }

  function leggi(testo) {
    if (!$("leggiVoce").checked || !("speechSynthesis" in window)) return;
    speechSynthesis.cancel();
    const u = new SpeechSynthesisUtterance(testo); u.lang = "it-IT";
    const voce = speechSynthesis.getVoices().find(v => v.lang?.startsWith("it")); if (voce) u.voice = voce;
    speechSynthesis.speak(u);
  }

  $("composer").addEventListener("submit", async (ev) => {
    ev.preventDefault();
    const testo = $("risposta").value.trim();
    if (!testo) { $("suggerimento").textContent = "Scrivi o detta una risposta prima di inviare."; return; }
    fermaDettatura();
    $("risposta").value = ""; $("invia").disabled = true;
    messaggio("da-studente", testo);
    const attesa = messaggio("da-recruiter scrive", "Il recruiter sta preparando la prossima domanda…");
    try {
      const r = await api("POST", `/api/colloquio/${stato.id}/risposta`, { testo });
      attesa.remove();
      if (r.fine) { messaggio("da-recruiter", "Grazie, abbiamo finito. Ora preparo il tuo riscontro."); await concludi(); }
      else nuovaDomanda(r.domanda, r.indice, r.totale);
    } catch { attesa.textContent = "Non riesco a contattare il simulatore. Riprova tra un momento."; $("risposta").value = testo; }
    finally { $("invia").disabled = false; }
  });
  $("risposta").addEventListener("keydown", (e) => { if (e.key === "Enter" && !e.shiftKey && !e.isComposing) { e.preventDefault(); $("composer").requestSubmit(); } });
  $("leggiVoce").addEventListener("change", () => { if (!$("leggiVoce").checked && "speechSynthesis" in window) speechSynthesis.cancel(); });

  // Dettatura con il riconoscimento vocale del browser (Chrome ed Edge). Il testo dettato finisce nel riquadro:
  // lo studente lo rilegge e lo corregge prima di inviarlo.
  const Riconoscimento = window.SpeechRecognition || window.webkitSpeechRecognition;
  let ascolto = null;
  // Brave ha la funzione ma spegne il servizio di Google che la fa funzionare: lì propongo la dettatura di Windows (Win+H).
  const suBrave = !!navigator.brave;
  const consiglioVoce = "Per dettare qui usa la dettatura di Windows: clic nel riquadro e premi Win+H. Oppure apri il simulatore in Edge o Chrome.";
  if (!Riconoscimento || suBrave) { $("microfono").disabled = true; $("microfono").title = consiglioVoce; if (suBrave) $("suggerimento").textContent = "Per dettare: clic nel riquadro e Win+H"; }
  $("microfono").addEventListener("click", () => ascolto ? fermaDettatura() : avviaDettatura());
  function avviaDettatura() {
    ascolto = new Riconoscimento(); ascolto.lang = "it-IT"; ascolto.continuous = true; ascolto.interimResults = true;
    const base = $("risposta").value ? $("risposta").value.trimEnd() + " " : "";
    ascolto.onresult = (e) => { let t = ""; for (const r of e.results) t += r[0].transcript; $("risposta").value = base + t; };
    ascolto.onerror = (e) => { $("suggerimento").textContent = e.error === "network" ? consiglioVoce : "Il microfono non è disponibile: controlla i permessi del browser, oppure usa Win+H."; };
    ascolto.onend = () => { ascolto = null; $("microfono").setAttribute("aria-pressed", "false"); };
    ascolto.start(); $("microfono").setAttribute("aria-pressed", "true");
    $("suggerimento").textContent = "Ti sto ascoltando… premi di nuovo il microfono per fermare.";
  }
  function fermaDettatura() { if (ascolto) { ascolto.stop(); ascolto = null; } $("microfono").setAttribute("aria-pressed", "false"); $("suggerimento").textContent = suBrave ? "Per dettare: clic nel riquadro e Win+H" : "Invio per inviare · Maiusc+Invio per andare a capo"; }

  // --- Risultato ---
  async function concludi() {
    vaiA("report"); $("attesa").hidden = false; $("contenutoReport").hidden = true;
    try {
      const r = await api("POST", `/api/colloquio/${stato.id}/concludi`);
      mostraReport(r);
    } catch { $("attesa").textContent = "Non sono riuscito a preparare il report. Riprova ricaricando la pagina."; }
  }

  function mostraReport({ report, turni, valutazioni }) {
    $("voto").textContent = report.voto != null ? `${report.voto} su 10` : "Nessun voto";
    const liv = $("livello"); liv.textContent = report.livello ? report.livello[0].toUpperCase() + report.livello.slice(1) : "";
    liv.hidden = !report.livello; liv.className = "livello " + (report.livello ?? "").replace(" ", "-");
    $("fraseVoto").textContent = report.fraseVoto;
    const avviso = report.parziale ? "Le risposte valutate erano poche: per questo non c'è un voto, solo qualche indicazione."
      : stato.config.modalita !== "gemini" ? "Modalità di prova: domande, punteggi e report sono di esempio. Con la chiave Gemini li prepara l'AI."
      : report.diRiserva ? "Questo riscontro è più breve del solito: l'AI non era disponibile, quindi è stato preparato dai punteggi." : "";
    $("avviso").textContent = avviso; $("avviso").hidden = !avviso;

    const riferimento = (id) => { const i = turni.findIndex(t => t.id === id); if (i < 0) return ""; const d = turni[i].domanda; return `Domanda ${i + 1} · ${d.length > 70 ? d.slice(0, 70) + "…" : d}`; };
    const punti = (lista, box) => { $(box).replaceChildren(...lista.map(p => { const li = crea("li"); li.append(crea("span", "rif", riferimento(p.turnoId)), document.createTextNode(p.testo)); if (p.consiglio) li.append(crea("span", "consiglio", p.consiglio)); return li; })); };
    punti(report.puntiForza, "forze"); punti(report.miglioramenti, "migliora");
    $("collegamento").textContent = report.collegamentoObiettivo; $("boxObiettivo").hidden = !report.collegamentoObiettivo;

    $("elencoDomande").replaceChildren(...turni.map(t => {
      const v = valutazioni.find(x => x.turnoId === t.id);
      const commento = !v ? "" : v.stato !== "Valutato" ? `Non valutata: ${v.motivo ?? ""}` : v.punteggi.filter(p => p.punteggio != null).map(p => p.motivazione).join(" ");
      const li = crea("li"); li.append(crea("div", "d", t.domanda), crea("div", null, t.risposta), crea("div", "c", commento)); return li;
    }));
    ["pdf", "docx", "txt"].forEach(f => { $("dl-" + f).href = `/api/colloquio/${stato.id}/riepilogo.${f}`; });
    $("attesa").hidden = true; $("contenutoReport").hidden = false;
  }

  $("nuovo").addEventListener("click", () => { stato.id = null; vaiA("config"); });

  avvia().catch(() => { $("modalita").textContent = "Simulatore non raggiungibile"; });
}
