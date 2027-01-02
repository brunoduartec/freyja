// Estado da partida: junta o motor de regras do MysteryWeb (rules/) ao mundo 3D. Sem DOM e sem three.js.
import { applyAction, availableActions, canAccuse, confront, createSession, isRefuted } from '../rules/investigation.mjs';
import { canTakeCaterpillar, createDay, deliver, isSunset, resolveSunset, spendAction, takeCaterpillar } from '../rules/day.mjs';
import { activeLeads, currentObjective, idleHint, initialKnown } from '../rules/guidance.mjs';
import { createLog, exportLog, logEvent } from '../rules/session-log.mjs';
import { Island } from './ilha.mjs';

// Dois jeitos de gastar o dia (spec 259): cada ação gasta luz, ou o relógio corre sozinho enquanto Nilo anda, como no Unity.
// No Unity a hora dura 90 s; aqui dura 45, porque a ilha é menor. Conversa e caderno param o relógio nos dois.
export const HOUR_SECONDS = 45, DAY_HOURS = 10;


export class Game {
  constructor(data, { seed = Math.floor(Math.random() * 4294967296), saved = null, ilha = null, pace = 'acao' } = {}) {
    this.data = data;
    this.pace = saved ? saved.pace ?? 'acao' : pace; // 'acao' ou 'corrido'
    this.ran = saved?.ran ?? 0;          // segundos corridos desde a última fração de luz
    this.played = saved?.played ?? 0;    // segundos de jogo, para comparar os dois jeitos
    this.ilha = new Island(data.island?.day ?? 1, saved?.ilha ?? ilha);
    this.items = new Set(saved?.items);       // o que Nilo carrega no bolso
    this.choices = saved?.choices ?? {};      // escolhas que alguém vai lembrar
    this.pairs = saved?.pairs ?? []; // comparações feitas: { a, b, kind }
    this.cleared = saved?.cleared ?? []; // o lagarto já fugiu das mãos destas pessoas
    if (saved) {
      this.state = saved.state;
      this.day = saved.day;
      this.log = saved.log;
      this.done = new Set(saved.done);
      this.seenLeads = new Set(saved.seenLeads);
      this.knownAt = new Map(saved.knownAt);
      this.sinceClue = saved.sinceClue;
      this.sunset = saved.sunset;
      this.signs = saved.signs ?? 0;
      this.outs = saved.outs ?? 0;
      this.accused = saved.accused ?? null;
      this.told = new Set(saved.told);
      return;
    }
    this.day = createDay(data, { seed });
    this.state = createSession(data, data.scenarios[0].id);
    this.log = logEvent(createLog({ caseId: data.id, seed }), 'start');
    this.done = new Set();
    this.seenLeads = new Set();
    this.knownAt = new Map();
    this.sinceClue = 0;
    this.sunset = null;
    this.signs = 0;
    this.outs = 0;        // saídas de suspeitos que já terminaram
    this.accused = null;  // { id, evidence }: acusação fechada no caderno
    this.told = new Set(); // avisos de Lara e Breno que já foram dados
    this.state = { ...this.state, knownEvidence: [...new Set([...this.state.knownEvidence, ...initialKnown(data)])] };
    this.state.markers = [...this.state.markers, ...this.ilha.markers(), ...[...this.ilha.heard].map(id => `ouvi-${id}`)];
    this.noteClues();
    this.leads();
  }

  save() {
    // Uma conversa interrompida recomeça do início: o assunto já fica marcado como ouvido.
    return {
      state: { ...this.state, dialogue: null }, day: this.day, log: this.log, done: [...this.done],
      seenLeads: [...this.seenLeads], knownAt: [...this.knownAt], sinceClue: this.sinceClue, sunset: this.sunset, signs: this.signs,
      outs: this.outs, accused: this.accused, told: [...this.told],
      ilha: this.ilha.save(), pace: this.pace, ran: this.ran, played: this.played, pairs: this.pairs, cleared: this.cleared, items: [...this.items], choices: this.choices,
    };
  }

  get flows() { return this.pace === 'corrido'; }
  get step() { return HOUR_SECONDS * DAY_HOURS / this.data.clock.actions; }
  // O relógio que corre sozinho. Devolve true quando a luz baixou mais um ponto.
  tick(dt) {
    if (!this.flows || this.over || this.day.over || this.day.remaining <= 0) return false;
    this.ran += dt;
    if (this.ran < this.step) return false;
    this.ran -= this.step;
    this.day = { ...this.day, remaining: this.day.remaining - 1 };
    return true;
  }
  // Minutos desde a meia-noite: o dia vai das 8h às 18h.
  get minutes() {
    const part = (this.spent + (this.flows && this.day.remaining > 0 ? this.ran / this.step : 0)) / this.data.clock.actions;
    return 8 * 60 + Math.floor(part * DAY_HOURS * 60 / 5 + 1e-6) * 5;
  }
  cost(actions) {
    if (!this.flows) return `${actions} ações`;
    const minutes = Math.round(actions / this.data.clock.actions * DAY_HOURS * 12) * 5;
    return `${Math.floor(minutes / 60)}h${String(minutes % 60).padStart(2, '0')}`;
  }
  get spent() { return this.data.clock.actions - this.day.remaining; }
  get over() { return Boolean(this.sunset); }
  evidence(id) { return this.data.evidence.find(item => item.id === id); }
  interaction(id) { return this.data.interactions.find(item => item.id === id); }
  person(id) { return this.data.characters.find(item => item.id === id); }
  refuted(id) { return isRefuted(this.data, this.state, id); }
  clues() { return this.state.knownEvidence.map(id => this.evidence(id)); }

  noteClues() {
    const fresh = this.state.knownEvidence.filter(id => !this.knownAt.has(id));
    for (const id of fresh) {
      this.knownAt.set(id, this.spent);
      this.ilha.learn(this.evidence(id));
      this.log = logEvent(this.log, 'clue', { evidenceId: id, remaining: this.day.remaining });
    }
    return fresh.map(id => this.evidence(id));
  }

  context() {
    const { state, data } = this;
    return {
      knownEvidence: state.knownEvidence,
      // Olhar de perto e perguntar pela vila não são pistas a seguir: contam como já feitos.
      askedInteractions: [...this.done, ...data.interactions.filter(i => /^d-(perto|vila)/.test(i.id)).map(i => i.id)],
      examinedInteractions: [...this.done, ...data.interactions.filter(i => /^c-ver/.test(i.id)).map(i => i.id)],
      reachedHypotheses: data.hypotheses
        .filter(h => h.alternatives.some(alt => alt.evidenceIds.every(id => state.knownEvidence.includes(id))))
        .map(h => h.id),
      actionsSinceClue: this.sinceClue,
      seenLeads: [...this.seenLeads],
      availableInteractionIds: availableActions(data, { ...state, dialogue: null }).map(a => a.interactionId).filter(Boolean),
    };
  }

  leads() {
    const leads = activeLeads(this.data, this.context());
    for (const lead of leads) {
      if (this.seenLeads.has(lead.id)) continue;
      this.seenLeads.add(lead.id);
      this.log = logEvent(this.log, 'lead', { leadId: lead.id, state: 'shown' });
    }
    return leads;
  }

  // A manhã do Dia 1 tem um lugar de cada vez: Joaquim, Rosa e a casa dela. Quem já saiu investigando por conta própria não fica preso.
  morning() {
    if (!this.data.house || this.spent > 5) return null;
    const did = id => this.done.has(id);
    if (!did('d-joaquim')) return this.spent < 3 ? { lead: 'L00', text: 'Fale com Joaquim, na saída do cais.' } : null;
    if (!did('c-convite')) return { lead: 'L-casa', text: 'Rosa perdeu alguma coisa. Ela está na porta de casa, a leste do largo.' };
    if (!this.shut() && !did('i-e11') && !did('i-rosa-2')) return { lead: 'L-casa-2', text: 'Entre na casa de Rosa e procure a agulha de rede.' };
    return null;
  }
  // Artur trancou a casa: por duas ações, nada aponta para ela.
  shut() { return this.spent < (this.choices.volta ?? 0); }
  // O que vale seguir agora: um lugar de manhã, até três no meio do dia, nenhum quando só falta o lagarto.
  focus() {
    const all = this.leads(), first = this.morning();
    if (first) return all.filter(l => l.id === first.lead);
    if (this.accused && this.lizardOut()) return [];
    return all.filter(l => (l.id !== 'L-casa-2' || this.done.has('c-convite')) && !(this.shut() && l.target.id === this.data.house)).slice(-3);
  }
  // Coisas que ainda contam algo num lugar. As que só mostram quem mora ali não entram na conta.
  left(label) { return this.things().filter(t => t.place === label && !/^c-ver/.test(t.id)).length; }
  // Quem roda sem achar nada ouve Lara ou Breno. Mostra o lugar, nunca o culpado.
  remind() {
    const lead = this.focus().at(-1);
    if (!lead) return null;
    return lead.target.type === 'place' ? `Breno: «E se a gente olhar ali, Nilão? ${lead.target.id}. Tá marcado no mapa.»` : `Lara: «Vale ouvir ${this.first(lead.target.id)}, gênio. Está no mapa.»`;
  }

  objective() {
    const ctx = this.context();
    return { text: currentObjective(this.data, ctx)?.text ?? 'Você já tem as respostas. Falta agir com o lagarto.', hint: idleHint(this.data, ctx) };
  }

  // Assuntos de uma pessoa ou de um lugar, com o que já foi feito.
  topics(target) {
    const open = new Set(availableActions(this.data, { ...this.state, dialogue: null }).map(a => a.interactionId));
    return this.data.interactions
      .filter(i => open.has(i.id) && (target.type === 'character' ? i.characterId === target.id : i.point?.label === target.id))
      .map(i => ({
        id: i.id, title: i.title, done: this.done.has(i.id),
        show: i.responseToEvidenceId ? this.evidence(i.responseToEvidenceId).title : null,
        free: Boolean(i.free) || Boolean(i.responseToEvidenceId) || (!i.point && this.done.has(i.id)),
      }))
      .filter(topic => target.type === 'character' || !topic.done);
  }

  // Abre um assunto e devolve as falas em ordem. Cada fala é entregue por next(), que registra as pistas dela.
  begin(id) {
    const interaction = this.interaction(id);
    const type = interaction.point ? 'examine' : interaction.responseToEvidenceId ? 'present' : 'talk';
    const leads = this.leads();
    const known = this.state.knownEvidence.length;
    const result = applyAction(this.data, this.state, { type, interactionId: id, evidenceId: interaction.responseToEvidenceId });
    if (!result.ok) return null;
    this.state = result.state;
    if (!this.flows && type !== 'present' && !interaction.free) this.day = spendAction(this.day, type === 'talk' && this.done.has(id) ? 'reread' : type).day;
    this.done.add(id);
    this.log = logEvent(this.log, type, { interactionId: id, evidenceId: interaction.responseToEvidenceId, remaining: this.day.remaining });
    for (const lead of leads) {
      const hit = lead.target.type === 'character' ? interaction.characterId === lead.target.id : interaction.point?.label === lead.target.id;
      if (hit) this.log = logEvent(this.log, 'lead', { leadId: lead.id, state: 'followed' });
    }
    this.open = { interaction, type, index: -1, known };
    return interaction;
  }

  next() {
    const { interaction, type } = this.open;
    this.open.index += 1;
    if (type !== 'examine') this.state = applyAction(this.data, this.state, { type: 'advance' }).state;
    const line = interaction.lines[this.open.index];
    if (!line) {
      if (this.state.knownEvidence.length > this.open.known) this.sinceClue = 0;
      else if (type !== 'present' && !interaction.free) this.sinceClue += 1;
      this.open = null;
      this.noteClues();
      return null;
    }
    // Ao examinar, o motor já entregou todas as pistas: elas aparecem na última fala.
    const last = this.open.index === interaction.lines.length - 1;
    return { ...line, clues: type !== 'examine' || last ? this.noteClues() : [], last };
  }

  // Bolso e escolhas ------------------------------------------------------
  take(item) {
    this.items.add(item);
    if (!this.state.markers.includes(`tem-${item}`)) this.state = { ...this.state, markers: [...this.state.markers, `tem-${item}`] };
  }
  drop(item) { this.items.delete(item); this.state = { ...this.state, markers: this.state.markers.filter(m => m !== `tem-${item}`) }; }
  // Mexer na rede de Celina adianta uma pista, e Rosa percebe.
  choose(key, value) {
    this.choices[key] = value;
    if (key !== 'rede' || value !== 'mexeu') return [];
    this.state = { ...this.state, knownEvidence: [...new Set([...this.state.knownEvidence, 'm-lenco'])] };
    this.sinceClue = 0;
    return this.noteClues();
  }
  // Coisas à vista: as que dá para examinar e as que ainda pedem um objeto.
  things() {
    const open = new Set(availableActions(this.data, { ...this.state, dialogue: null }).map(a => a.interactionId));
    return this.data.interactions.filter(i => i.point && !this.done.has(i.id) && (open.has(i.id) || (i.needs && !this.items.has(i.needs))))
      .map(i => ({ id: i.id, title: i.title, place: i.point.label, needs: i.needs && !this.items.has(i.needs) ? i.needs : null }));
  }

  lizardOut() { return !this.over && this.day.caterpillar !== 'held' && canTakeCaterpillar(this.data, this.state.knownEvidence); }
  get holding() { return this.day.caterpillar === 'held'; }

  catchLizard() {
    const before = this.day.remaining, result = takeCaterpillar(this.data, this.day, this.state.knownEvidence);
    if (result.ok) {
      this.day = this.flows ? { ...result.day, remaining: before } : result.day;
      this.log = logEvent(this.log, 'take', { remaining: this.day.remaining });
    }
    return result.ok;
  }

  supported(personId, evidenceIds) { return canAccuse(this.data, this.state, personId, evidenceIds); }

  // Caderno: o que se sabe de cada suspeito.
  suspects() {
    return this.data.suspects.map(id => {
      const name = this.person(id).name.split(' ')[0], clues = this.clues().filter(c => c.about === name);
      return { id, name, clues, explained: clues.filter(c => this.refuted(c.id)).length };
    });
  }

  // Escreve a desconfiança: duas pistas sobre a pessoa, de fontes diferentes, que nada explique.
  // O caderno trata culpado e inocente do mesmo jeito: quem confirma é o lagarto.
  accuse(personId, evidenceIds) {
    const name = this.person(personId).name.split(' ')[0], picked = evidenceIds.map(id => this.evidence(id));
    const explained = picked.find(e => this.refuted(e.id));
    const ok = picked.length > 1 && picked.every(e => e.about === name) && new Set(picked.map(e => e.origin_id)).size > 1 && !explained;
    this.log = logEvent(this.log, 'accuse', { characterId: personId, evidenceIds, result: !ok ? 'recusada' : this.supported(personId, evidenceIds) ? 'sustentada' : 'fraca' });
    if (ok) this.accused = { id: personId, evidence: evidenceIds };
    return { ok, text: ok ? 'Anotado. Só o lagarto vai dizer se você está certo.'
      : evidenceIds.length < 2 ? 'Marque duas pistas.'
        : !explained ? `Marque duas pistas sobre ${name}.`
          : this.struck(explained.id) ? `«${explained.title}» já tem outra explicação. Escolha outra pista.`
            : `Espere: algo nesta página explica «${explained.title}». Compare as duas.` };
  }
  get ready() { return this.supported(this.data.possessed, this.clues().filter(c => c.signOf === this.data.possessed && !this.refuted(c.id)).map(c => c.id)); }

  // Onde ainda dá para descobrir o lagarto, quando metade do dia passa sem ninguém falar dele.
  lizardSource() {
    if (canTakeCaterpillar(this.data, this.state.knownEvidence)) return null;
    const open = new Set(this.context().availableInteractionIds);
    const found = this.data.interactions.find(i => open.has(i.id) && i.lines.some(l => l.effects?.evidence?.some(id => this.data.caterpillar.foundBy.includes(id))));
    return found ? found.point ? { type: 'place', id: found.point.label } : { type: 'character', id: found.characterId } : null;
  }

  // Um aviso de Lara ou Breno, cada um uma vez por dia. Nunca diz quem é.
  nudge() {
    if (this.over || this.day.over) return null;
    const once = (key, text) => { this.told.add(key); return text; }, left = this.day.remaining, source = this.lizardSource();
    if (!this.told.has('late') && left <= 5 && left > 1 && !source) return once('late', `Lara: «${this.flows ? 'O sol já tá baixando' : `Só mais ${left} ações`}, gênio. Mesmo sem certeza, entrega o lagarto. Pior é esperar o grito.»`);
    if (!this.told.has('ready') && !this.accused && this.ready) return once('ready', 'Lara: «Já dá pra apontar alguém, gênio. Abre o caderno e escreve de quem você desconfia.»');
    if (!this.told.has('lizard') && source && this.spent >= this.data.clock.actions * .35) {
      return once('lizard', `Breno: «E o bicho rosa, Nilão? Sem ele não adianta saber quem é. ${source.type === 'place' ? `Vamos olhar: ${source.id}.` : `Pergunta pra ${this.person(source.id).name.split(' ')[0]}.`}»`);
    }
    return null;
  }

  // Duas vezes por dia, dois suspeitos saem sozinhos ao mesmo tempo. Devolve quem sai agora, ou null.
  outing() {
    const part = this.spent / this.data.clock.actions, due = part >= .5 ? 2 : part >= .2 ? 1 : 0;
    if (this.over || this.day.over || this.turned || due <= this.outs) return null;
    let mix = Math.floor(this.day.seed / 16);
    const all = [...this.data.suspects], order = [];
    while (all.length) { order.push(...all.splice(mix % all.length, 1)); mix = Math.floor(mix / 5); }
    if (!this.outs) return order.slice(0, 2);
    const missed = order.slice(0, 2).filter(id => !this.state.knownEvidence.includes(`f-${id}`));
    return [...order.slice(2), ...missed].slice(0, 2);
  }
  witness(id) {
    const evidence = `f-${id}`;
    if (!this.state.knownEvidence.includes(evidence)) this.state = { ...this.state, knownEvidence: [...this.state.knownEvidence, evidence] };
    this.sinceClue = 0;
    this.log = logEvent(this.log, 'follow', { characterId: id, remaining: this.day.remaining });
    this.noteClues();
    return this.evidence(evidence);
  }

  give(personId, evidenceIds) {
    const supported = this.supported(personId, evidenceIds);
    const before = this.day.remaining;
    const result = deliver(this.data, this.day, personId, { supported });
    if (!result.ok) return result;
    this.day = result.day;
    if (!result.correct && this.accused?.id === personId) this.accused = null;
    if (!result.correct) this.cleared = [...this.cleared, personId];
    this.log = logEvent(this.log, 'deliver', { characterId: personId, correct: result.correct, cost: before - this.day.remaining, result: supported ? 'sustentada' : 'chute', remaining: this.day.remaining });
    return { ...result, supported };
  }

  // Compara duas pistas. O resultado fica escrito na página.
  compare(a, b) {
    const against = (x, y) => (this.evidence(x).claimIds ?? []).some(id => { const claim = this.data.claims.find(c => c.id === id); return claim?.true === false && (claim.refutedBy ?? []).includes(y); });
    if (!against(a, b) && against(b, a)) [a, b] = [b, a];
    const { result } = confront(this.data, this.state, a, b);
    const about = this.evidence(a).about, watched = this.data.suspects.some(id => this.person(id).name.split(' ')[0] === about) && about === this.evidence(b).about;
    // Entre duas pistas do mesmo suspeito, "combinam" só apareceria com o culpado. O caderno não entrega isso.
    const kind = result === 'supports' && watched ? 'nothing' : result;
    this.log = logEvent(this.log, 'confront', { pair: [a, b], result });
    const pair = this.pairs.find(p => (p.a === a && p.b === b) || (p.a === b && p.b === a)) ?? { a, b, kind };
    if (!this.pairs.includes(pair)) this.pairs.push(pair);
    return pair;
  }
  verdict({ a, b, kind }) {
    const [one, two] = [a, b].map(id => `«${this.evidence(id).title}»`);
    return kind === 'contradicts' ? `Não bate: ${two} dá outra explicação para ${one}.` : kind === 'supports' ? `Combina: ${one} e ${two} contam a mesma coisa.` : `${one} e ${two}: uma não desmente a outra.`;
  }
  struck(id) { return this.pairs.some(p => p.kind === 'contradicts' && p.a === id); }

  // Caderno: em que página cada pista foi parar.
  first(id) { return this.person(id).name.split(' ')[0]; }
  page(clue) {
    const question = Island.filed(this.ilha.day, clue.id);
    if (question && this.ilha.open(question)) return 'Ilha';
    return clue.about ?? (clue.source.kind === 'person' ? clue.source.label.split(' ')[0] : 'Hoje');
  }
  // Todo mundo de quem se sabe algo: o que disse e o que se sabe a respeito. As três ou quatro portas vêm primeiro.
  people() {
    const known = this.clues(), doors = this.data.suspects;
    return this.data.characters.map(c => {
      const name = this.first(c.id), about = known.filter(e => e.about === name), said = known.filter(e => e.source.kind === 'person' && e.source.id === c.id && e.about !== name && e.nature === 'testimony');
      return { id: c.id, name, about, said, door: doors.includes(c.id) };
    }).filter(p => p.door || p.about.length || p.said.length).sort((a, b) => b.door - a.door);
  }
  loose() { return this.clues().filter(e => this.page(e) === 'Hoje'); }

  solve(part, given) {
    const ok = this.ilha.answer(part, given);
    if (ok) this.state = { ...this.state, markers: [...new Set([...this.state.markers, ...this.ilha.markers()])] };
    return ok;
  }

  // A possessão cresce com o dia: 1 = um grito ao longe, 2 = o galo canta fora de hora. Devolve o sinal novo, uma vez.
  sign() {
    const part = this.spent / this.data.clock.actions;
    const now = this.day.over ? 0 : part >= .7 ? 2 : part >= .4 ? 1 : 0;
    if (now <= this.signs) return 0;
    this.signs = now;
    if (!this.state.markers.includes('grito')) this.state = { ...this.state, markers: [...this.state.markers, 'grito'] };
    return now;
  }

  // O sol tocou o mar e ninguém trouxe a pessoa de volta: ela grita, e o lagarto já não serve.
  get turned() { return !this.over && !this.open && !this.day.over && isSunset(this.day); }

  // Entre as vítimas do dia, a coisa prefere quem falou com Nilo.
  doomed() {
    const met = new Set([...this.done].map(id => this.interaction(id)?.characterId));
    const all = this.data.victims, known = all.filter(id => met.has(id)), pool = known.length ? known : all;
    return pool[Math.floor(this.day.seed / 4) % pool.length];
  }

  // Fecha o dia quando a luz acaba ou alguém é curado. Devolve o desfecho uma única vez.
  settle() {
    if (this.sunset || this.open || !isSunset(this.day)) return null;
    const cured = this.day.outcome === 'cured';
    const resolved = resolveSunset({ ...this.data, victims: [this.doomed()] }, this.day);
    this.day = resolved.day;
    this.sunset = {
      outcome: this.day.outcome, victim: this.day.victim,
      text: cured ? `${this.person(this.data.possessed).name} voltou a si com o lagarto nas mãos.` : `${this.person(this.data.possessed).name.split(' ')[0]} matou ${this.person(this.day.victim).name} e voltou a si sem lembrar de nada.`,
    };
    this.log = logEvent(this.log, 'sunset', { outcome: this.day.outcome, victim: this.day.victim, remaining: this.day.remaining });
    return this.sunset;
  }

  report() {
    const out = JSON.parse(exportLog(this.log, this.day, this.state.knownEvidence, Object.fromEntries(this.knownAt)));
    return JSON.stringify({ ...out, tempo: this.pace, segundos: Math.round(this.played) }, null, 2);
  }
}
