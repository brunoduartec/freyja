// Culpado sorteado: quatro possíveis no Dia 1 e três nos Dias 2 e 3 (suspects-later.mjs). Cada suspeito tem os mesmos quatro assuntos em toda partida:
// observar a pessoa, olhar um lugar e ouvir duas testemunhas. Só o conteúdo muda, para o menu não entregar a resposta.
// Na versão inocente, o que parece estranho (a primeira pista) tem explicação em outra.
import { LATER, OUTINGS, SIDE } from './suspects-later.mjs';
export const POOLS = { 1: ['artur', 'rosa', 'nuno', 'rita'], 2: ['luana', 'sara', 'dalva'], 3: ['ivo', 'mauro', 'ines'] };
export const POOL = POOLS[1];
export const suspectOf = (seed, day = 1) => POOLS[day][(seed >>> 0) % POOLS[day].length];
const O = 'Observação';

// slot: [id da pista, id do assunto, título do assunto, alvo, condição]
// versão: { t: título da pista, d: descrição, l: falas }. Na inocente, 'explains' desmente a estranheza.
const FILES = {
  artur: {
    slots: [['e12', 'i-e12'], ['e11', 'i-e11'], ['e23', 'i-e23'], ['e22', 'i-e22']],
    guilty: null, // o caso escrito do Dia 1 já é este
    clear: [
      { t: 'Artur risca um nome', d: 'Artur repete a contagem, risca um nome com a unha e não chama o filho.', l: [['Artur', 'Trinta e três. Ontem eram trinta e três e mais um. Mais um, visitante.'], [O, 'Caio passa por perto e Artur não chama. Risca um nome no caderno com a unha, sempre o mesmo.']] },
      { explains: true, t: 'O nome furado na folha', d: 'Na folha de ontem, o nome riscado é o do marinheiro morto. A de hoje está inteira e em dia.', l: [[O, 'A folha de hoje está inteira, com a letra firme de Artur. A de ontem, embaixo, tem um nome riscado até furar o papel.'], [O, 'É o do marinheiro. Ao lado, a hora em que Artur o deixou dormir em terra.']] },
      { explains: true, t: 'Rosa e a culpa de Artur', d: 'Rosa conta que Artur deixou o marinheiro dormir em terra e não se perdoa.', l: [['Rosa', 'O homem pediu pra dormir em terra e o Artur deixou. Assinou e tudo. O nome que ele risca é o do morto, criatura.'], ['Rosa', 'Não dormiu e não comeu, mas gritou com todo mundo. É ele, sim.']] },
      { t: 'Caio e a madrugada do pai', d: 'Caio conta que o pai o acordou de madrugada só para ver se ele estava em casa.', l: [['Caio', 'Ele abriu a minha porta de madrugada, cara. Perguntou a hora. Quer dizer, ele tem relógio.'], ['Caio', 'Acho que só queria ver se eu tava lá. Depois mandou eu dormir gritando.']] },
    ],
  },
  rosa: {
    slots: [
      ['s-rosa-1', 'i-rosa-1', 'Observar Rosa com as redes', { characterId: 'rosa' }],
      ['s-rosa-2', 'i-rosa-2', 'Puxar o fio solto da rede', { place: 'Casa dos Marçal (B1)' }],
      ['s-rosa-3', 'i-rosa-3', 'Perguntar a Caio sobre a mãe', { characterId: 'caio' }],
      ['s-rosa-4', 'i-rosa-4', 'Perguntar a Artur sobre Rosa', { characterId: 'artur' }],
    ],
    guilty: [
      { t: 'O nó que Rosa desfaz', d: 'Rosa dá um nó com uma das mãos e o desfaz com a outra, sem notar. Está educada demais.', l: [['Rosa', 'Pode se sentar onde preferir. Obrigada pela visita.'], [O, 'Ela remenda sem olhar. O nó que a mão direita faz, a esquerda desfaz. Um prato esfria ao lado, e ela não me oferece.']] },
      { t: 'A rede que não avança', d: 'Na rede de Rosa, cada nó foi feito, desfeito e feito de novo no mesmo lugar. A noite inteira, e nenhuma carreira a mais.', l: [[O, 'Cada nó foi feito, desfeito e feito de novo. O fio está gasto sempre no mesmo ponto.'], [O, 'É trabalho de uma noite inteira, e a rede não tem uma carreira a mais.']] },
      { t: 'Caio e o “moço”', d: 'Caio conta que a mãe serviu café e o chamou de moço.', l: [['Caio', 'Ela me serviu café e falou “de nada, moço”. Moço, cara! Eu ri. Quer dizer, ela tava brincando.'], ['Caio', 'Ela não riu. Ficou esperando eu ir embora.']] },
      { t: 'Artur e a agulha de Rosa', d: 'Artur conta que Rosa deixou levarem a agulha dela sem reclamar.', l: [['Artur', 'Sete e dez, o Raul levou a agulha dela. A agulha da Rosa. Sabe o que ela disse? “Fique à vontade.”'], ['Artur', 'Vinte e tantos anos com ela, visitante. Nem o padre leva aquela agulha.']] },
    ],
    clear: [
      { t: 'Sangue na manga de Rosa', d: 'Rosa esconde as mãos embaixo da rede, e há sangue seco na manga dela.', l: [['Rosa', 'Não encosta. Hoje não. Tem peixe pra limpar, se quer ser útil, criatura.'], [O, 'Ela enfia as mãos embaixo da rede quando chego. Na manga há sangue seco.']] },
      { explains: true, t: 'Sangue na carreira nova', d: 'O fio da rede de Rosa acaba numa mancha de sangue pequena. Ela se cortou ali, remendando no escuro, e terminou a carreira mesmo assim.', l: [[O, 'O fio para numa mancha de sangue seco, pequena. A agulha escapou bem aqui, no escuro.'], [O, 'Depois da mancha os nós seguem tortos, mas seguem. Ela terminou a carreira.']] },
      { explains: true, t: 'Caio e o corte da mãe', d: 'Caio conta que a mãe cortou a mão de madrugada, remendando rede no escuro.', l: [['Caio', 'Ela cortou a mão remendando no escuro, cara. Depois do grito ela não deixou acender a luz.'], ['Caio', 'Mandou eu não contar. Eu falei “deixa comigo”. Quer dizer… Você não ouviu isso de mim.']] },
      { t: 'Artur e os gritos de Rosa', d: 'Artur diz que Rosa xingou a casa inteira desde cedo.', l: [['Artur', 'Xingou a mim, ao Raul e ao peixe. Nessa ordem. Às seis e vinte. Por que a pergunta?']] },
    ],
  },
  nuno: {
    slots: [
      ['s-nuno-1', 'i-nuno-1', 'Observar Nuno com os papéis', { characterId: 'nuno' }],
      ['s-nuno-2', 'i-nuno-2', 'Olhar o canto de Nuno', { place: 'Galpão do cais' }],
      ['s-nuno-3', 'i-nuno-3', 'Perguntar a Lídia sobre o marido', { characterId: 'lidia' }],
      ['s-nuno-4', 'i-nuno-4', 'Perguntar a Rita sobre Nuno', { characterId: 'rita' }],
    ],
    guilty: [
      { t: 'Nuno fala alto', d: 'Nuno fala alto e continua assinando fora do papel, sem perceber.', l: [['Nuno', 'Bom dia! Embarque é comigo! Quem quiser ir, vai!'], [O, 'A rua inteira se vira, menos ele. A assinatura que ele faz sai do papel e segue pela mesa.']] },
      { t: 'Três vias, três nomes', d: 'Nas três vias do mesmo embarque, Nuno escreveu nomes diferentes, e um deles é o dele.', l: [[O, 'Três vias do mesmo embarque. Na primeira está o nome de Ivo. Na segunda, o de Lídia.'], [O, 'Na terceira, Nuno escreveu o próprio nome, uma vez por cima da outra, até rasgar o papel.']] },
      { t: 'Lídia não dormiu', d: 'Lídia conta que o marido passou a noite de pé, olhando para ela, e não a chamou pelo nome.', l: [['Lídia', 'Primeiro, ele não se deitou. Segundo, ficou de pé ao lado da cama, me olhando.'], ['Lídia', 'Terceiro, hoje me chamou de “a senhora”. Eu tranquei a Bia no quarto. Não me pergunte o quarto.']] },
      { t: 'Nuno sem recibo', d: 'Rita conta que Nuno comprou fiado e não pediu recibo.', l: [['Rita', 'Comprou fiado e não pediu recibo. O Nuno. Anotado, sublinhado e com exclamação.'], ['Rita', 'Perguntei se queria em três vias. Ele falou “vias de quê?”.']] },
    ],
    clear: [
      { t: 'Nuno esconde um papel', d: 'Nuno dobra um papel depressa, esconde no sapato e diz que não estava em lugar nenhum ontem.', l: [['Nuno', 'Fala baixo, seu Nilo. Ontem à noite eu não estava em lugar nenhum. Tecnicamente.'], [O, 'Ele dobra um papel em quatro e enfia dentro do sapato, achando que não vi.']] },
      { explains: true, t: 'Nove cartas amassadas', d: 'No cesto de Nuno há nove cartas a Ivo que ele não conseguiu terminar.', l: [[O, 'No cesto, nove folhas amassadas. Todas começam igual: «Ivo, tecnicamente, eu sinto muito».'], [O, 'A nona chega até a segunda linha.']] },
      { explains: true, t: 'Lídia e a carta', d: 'Lídia conta que Nuno passou a noite escrevendo um pedido de desculpa a Ivo.', l: [['Lídia', 'Primeiro, é uma carta. Segundo, é para o Ivo, por causa do visto. Terceiro, ele esconde de mim no sapato.'], ['Lídia', 'Eu remendo as meias dele. É claro que eu sei.']] },
      { t: 'Nuno e as três vias', d: 'Rita conta que Nuno comprou papel de carta e pediu recibo em três vias.', l: [['Rita', 'Nove folhas de papel de carta. Recibo em três vias, uma para o recibo do recibo. Anotado. Igualzinho a sempre.']] },
    ],
  },
  rita: {
    slots: [
      ['s-rita-1', 'i-rita-1', 'Observar Rita no balcão', { characterId: 'rita' }],
      ['s-rita-2', 'i-rita-2', 'Ler o quadro de recados', { place: 'Sala comunitária' }],
      ['s-rita-3', 'i-rita-3', 'Perguntar a Luana sobre Rita', { characterId: 'luana' }],
      ['s-rita-4', 'i-rita-4', 'Perguntar a Marina sobre Rita', { characterId: 'marina' }],
    ],
    guilty: [
      { t: 'O mesmo número', d: 'Rita escreve o mesmo número linha após linha, com o lápis já quebrado, e não cobra ninguém.', l: [['Rita', 'Pode levar. Paga quando quiser.'], [O, 'Ela escreve sem olhar. Trinta, trinta, trinta, até o fim da página. O lápis quebrou, e ela segue com a madeira.']] },
      { t: 'Uma palavra por linha', d: 'O recado de hoje, na letra de Rita, repete uma palavra só: “abre”.', l: [[O, 'O recado de ontem é de Rita: miúdo, cheio de contas e com dois avisos de cobrança.'], [O, 'O de hoje tem a mesma letra e uma palavra só, repetida em todas as linhas: «abre».']] },
      { t: 'Luana e o troco errado', d: 'Luana conta que Rita errou o troco três vezes e não discutiu.', l: [['Luana', 'Ela me deu troco errado três vezes. A meu favor! Você conhece alguém que erra assim?'], ['Luana', 'Perguntei se estava bem e ela disse “sim”. Só “sim”. Quando foi que a Rita respondeu só “sim”?']] },
      { t: 'Marina e a venda no escuro', d: 'Marina encontrou Rita às cinco da manhã no balcão, no escuro, atendendo ninguém.', l: [['Marina', 'Fui acender o lampião da venda às cinco. Ela já estava no balcão, no escuro, atendendo ninguém.'], ['Marina', 'Eu não pisquei, campeão. Ela também não.']] },
    ],
    clear: [
      { t: 'Rita senta no caderno', d: 'Rita fecha o caderno depressa e senta em cima dele para ninguém ler.', l: [['Rita', 'Vai levar alguma coisa? Não? Então anda, zero compras.'], [O, 'Ela fecha o caderno quando chego e senta em cima dele. O lápis fica atrás da orelha, tremendo um pouco.']] },
      { explains: true, t: 'O recado de Rita', d: 'Num recado na sala, Rita pede que quem estava na rua na hora do grito vá falar com ela.', l: [[O, 'Letra miúda de Rita: «Quem estava na rua na hora do grito, venha falar comigo no balcão».'], [O, 'Embaixo, mais apertado: «Não conto a ninguém. Se for contar, aviso antes».']] },
      { explains: true, t: 'Luana e a lista de Rita', d: 'Luana conta que Rita anota quem estava fora de casa na hora do grito e tem medo de mostrar.', l: [['Luana', 'Quem disse que ela está estranha? Ela está fazendo uma lista. Quem estava fora de casa na hora do grito.'], ['Luana', 'E com que palavras ela ia mostrar isso, se o pai de alguém está nela?']] },
      { t: 'Marina e a cobrança', d: 'Marina diz que Rita cobrou uma conta antiga, com juros.', l: [['Marina', 'Me cobrou o pavio de março. Com juros. Está ótima, campeão.']] },
    ],
  },
};
Object.assign(FILES, LATER);
const NAMES = { artur: 'Artur', rosa: 'Rosa', nuno: 'Nuno', rita: 'Rita', luana: 'Luana', sara: 'Sara', dalva: 'Dalva', ivo: 'Ivo', mauro: 'Mauro', ines: 'Inês' };
const HINTS = {
  rosa: ['Caderno: há algo diferente em Rosa. Caio mora com ela e pode saber.', 'caio'],
  nuno: ['Caderno: há algo diferente em Nuno. Lídia é casada com ele e pode saber.', 'lidia'],
  rita: ['Caderno: há algo diferente em Rita. Luana conversa muito com ela.', 'luana'],
  sara: ['Caderno: há algo diferente em Sara. Tomás é filho dela e estava na turma.', 'tomas'],
  dalva: ['Caderno: há algo diferente em Dalva. Ela passou cedo na casa de Joana.', 'joana'],
  mauro: ['Caderno: há algo diferente em Mauro. Duda é filha dele.', 'duda'],
  ines: ['Caderno: há algo diferente em Inês. Osvaldo não dorme e escuta a rua a noite toda.', 'osvaldo'],
};

export function cast(data, who, day = 1) {
  data.possessed = who;
  data.suspects = POOLS[day];
  data.victims = data.victims.filter(id => id !== who && !POOLS[day].includes(id));
  for (const id of POOLS[day]) {
    const file = FILES[id], guilty = id === who, facts = (guilty ? file.guilty : file.clear) ?? file.slots.map(() => ({ keep: true }));
    const odd = `claim-estranho-${id}`;
    file.slots.forEach(([evidenceId, interactionId, title, target], n) => {
      const fact = facts[n], old = fact.keep && (!fact.unless || fact.unless === who);
      let interaction = data.interactions.find(i => i.id === interactionId);
      if (!interaction) {
        interaction = { id: interactionId, title, condition: { allEvidence: [] }, ...(target.place ? { point: { ...data.interactions.find(i => i.point?.label === target.place)?.point, label: target.place } } : target) };
        // Observar vem primeiro na lista: é por onde a suspeita começa.
        if (n) data.interactions.push(interaction); else data.interactions.unshift(interaction);
      }
      let evidence = data.evidence.find(e => e.id === evidenceId);
      if (!evidence) data.evidence.push(evidence = { id: evidenceId, origin_id: `o-${evidenceId}` });
      if (!old) {
        interaction.lines = fact.l.map(([speaker, text], i) => ({ speaker, text, ...(i === fact.l.length - 1 && { effects: { evidence: [evidenceId] } }) }));
        const seen = fact.l.at(-1)[0] === O;
        const label = interaction.point?.label ?? data.characters.find(c => c.id === (seen ? id : interaction.characterId)).name;
        Object.assign(evidence, {
          title: fact.t, description: fact.d, nature: seen ? 'observation' : 'testimony',
          source: { kind: interaction.point ? 'place' : 'person', id: interaction.characterId ?? label, label },
        });
      }
      evidence.about = NAMES[id];
      // Culpado com o caso já escrito mantém os sinais que o caso marca.
      if (guilty && !file.guilty) return;
      delete evidence.signOf;
      Object.assign(evidence, { claimIds: !guilty && n === 0 ? [odd] : [], ...((guilty || n === 0) && { signOf: id }) });
    });
    // A saída do meio do dia: quem segue de longe vê mais um sinal, ou o motivo do segredo.
    const out = OUTINGS[id], [t, d] = guilty ? out.guilty : out.clear;
    data.evidence.push({ id: `f-${id}`, origin_id: `o-f-${id}`, title: t, description: d, about: NAMES[id], nature: 'observation', source: { kind: 'place', id: out.to, label: out.to }, claimIds: [], ...(guilty && { signOf: id }) });
    if (!guilty) data.claims.push({ id: odd, text: `O que ${NAMES[id]} esconde é a possessão.`, true: false, refutedBy: [...file.slots.filter((_, n) => facts[n].explains).map(s => s[0]), `f-${id}`] });
  }
  for (const [key, topics] of Object.entries(SIDE)) if (key === who || (key.startsWith('not-') && POOLS[day].includes(key.slice(4)) && key.slice(4) !== who)) {
    for (const [id, lines] of Object.entries(topics)) data.interactions.find(i => i.id === id).lines = lines.map(([speaker, text]) => ({ speaker, text }));
  }
  const settle = id => { data.claims.find(c => c.id === id).true = true; };
  const g = data.guidance, pick = c => g.objectives.find(o => o.conclusion === c), lead = id => g.leads.find(l => l.id === id);
  if (day === 1 && who !== 'artur') settle('claim-pai-cansado');
  if (day === 2) {
    if (who !== 'luana') { settle('claim-luana-otima'); lead('L08').text = 'Caderno: Sara contou da manhã de Luana. Diga a Helena o que ela viu.'; }
    if (who === 'sara') settle('claim-sara-estranha');
  }
  if (day === 3) {
    const bag = data.evidence.find(e => e.id === 'e01');
    bag.about = 'Ivo';
    if (who !== 'ivo') { settle('claim-ivo-igual'); bag.claimIds = [...bag.claimIds, 'claim-estranho-ivo']; }
    if (who === 'mauro') settle('claim-mauro-estranho');
  }

  const signs = [...FILES[who].slots.map(s => s[0]), `f-${who}`], who3 = day === 1 ? 'C3' : 'C2';
  data.hypotheses.find(h => h.id === `h-${who3.toLowerCase()}`).alternatives = signs.flatMap((a, i) => signs.slice(i + 1).map(b => ({ evidenceIds: [a, b], minOrigins: 2 })));
  const names = POOLS[day].map(id => NAMES[id]), last = names.pop();
  Object.assign(pick(who3), { text: `${names.join(', ')} ou ${last}: quem deixou de ser quem era?`, hint: 'Todos têm algo estranho hoje. Pergunte a quem convive com cada um: um segredo tem explicação, a possessão não.' });
  const top = day === 1 ? ['C3', 'C7', 'C4'] : ['C2', 'C5', 'C4'];
  if (day === 1) Object.assign(pick('C7'), { text: 'O que devolve uma pessoa ao que ela era?' });
  g.objectives.sort((a, b) => top.includes(b.conclusion) - top.includes(a.conclusion));
  if (day === 1) Object.assign(lead('L10'), { text: 'Caderno: a folha do cais diz algo sobre Artur, e Caio passa o dia por lá. Pergunte o que ele viu.' });
  for (const id of POOLS[day]) if (HINTS[id]) {
    g.leads.push({ id: `L-${id}`, afterEvidence: day === 1 ? 'e24' : null, target: { type: 'character', id }, text: `Joaquim: a porta de ${NAMES[id]} bateu antes de clarear. Observe o que ${NAMES[id]} faz.` });
    g.leads.push({ id: `L-${id}-2`, afterEvidence: FILES[id].slots[0][0], target: { type: 'character', id: HINTS[id][1] }, text: HINTS[id][0] });
  }
}

// O que se conta no Dia 2 sobre quem estava possuído no Dia 1. [quem fala em e16, título, descrição, falas], [falas de Rosa em e17, descrição]
const LATE = 'Se tem outro assim hoje, não espera o sol baixar.';
const HAND = 'Só não sai entregando aquele bicho rosa pra qualquer um, criatura. Na mão errada ele foge, e aí vai procurar de novo.';
export const MORNING = {
  artur: {
    death: [['artur', 'O que Artur lembra', 'Artur não lembra do que fez ao pôr do sol e diz que não se deve esperar por ele.', ['Eu tava contando. Só contando. Depois eu tava no largo, e todo mundo olhava para as minhas mãos. Que horas eram? Eu não sei, visitante.', 'Se tem outro assim hoje, não espera o sol baixar. Comigo esperaram.']],
      ['Achei que era febre. Febre! Eu servi o prato dele no almoço, criatura.', 'O lagarto teria trazido o Artur de volta. Tem que ser na pessoa certa: na mão errada ele foge.']],
  },
  rosa: {
    cured: [['artur', 'O que Artur viu', 'Artur conta que o lagarto trouxe Rosa de volta e que não se deve esperar o sol baixar.', ['Eu contei os peixes, as redes e as horas. Não contei que ela passou o dia sem me xingar. Aí ela pegou o bicho e me chamou de inútil. Nunca fiquei tão contente.', LATE]],
      ['Uma mão dava o nó, a outra desfazia. Aí você me enfiou aquele bicho no colo, e as duas voltaram a ser minhas.', HAND]],
    death: [['artur', 'O que Artur não viu', 'Artur passou o dia ao lado de Rosa e não percebeu. Diz que não se deve esperar o sol baixar.', ['Eu tava do lado dela o dia inteiro e não vi. Agora ela esfrega o chão do largo. Já tá limpo. Ela continua.', LATE]],
      ['Não olha pra minha mão. … Eu não lembro. Pergunto, e ninguém quer me contar.', 'Aquele bicho rosa teria tirado isso de mim. Mas tem que ser na pessoa certa, criatura. Na errada ele foge.']],
  },
  nuno: {
    cured: [['nuno', 'O que Nuno sentiu', 'Nuno conta que, com o lagarto na mão, voltou a reconhecer o nome de Lídia.', ['Tecnicamente, seu Nilo, eu não estava. Alguém assinava por mim. Aí o senhor me pôs aquele lagarto na mão, e eu li o nome da Lídia. E era ela.', 'Se houver outro hoje, não espere o sol baixar. Eu procurei o formulário. Não tem.']],
      ['O Nuno falou alto o dia inteiro. Aí pegou o bicho e voltou a cochichar. Nunca gostei tanto de não ouvir ninguém.', HAND]],
    death: [['nuno', 'O que Nuno lembra', 'Nuno não lembra do que fez ao pôr do sol e diz que não se deve esperar por ele.', ['Eu pedi o registro de ontem, e ninguém quis me dar. Tecnicamente, eu sei o que isso quer dizer, seu Nilo. Fala baixo.', 'Se houver outro hoje, não espere o sol baixar. Por mim, esperaram.']],
      ['O Nuno me deu bom-dia gritando. O Nuno! E eu achei graça, criatura.', 'Aquele bicho rosa teria tirado a coisa dele. Mas tem que ser na pessoa certa. Na mão errada ele foge.']],
  },
  rita: {
    cured: [['artur', 'O que Artur viu', 'Artur conta que o lagarto trouxe Rita de volta e que não se deve esperar o sol baixar.', ['A menina me deu troco a mais e eu aceitei. Aí ela pegou aquele bicho e me cobrou a diferença. Com hora e tudo. Voltou.', LATE]],
      ['Achei que era sono. Aí a menina segurou o bicho e me chamou de mentirosa. Quase chorei.', HAND]],
    death: [['artur', 'O que Artur não perguntou', 'Artur notou o troco errado de Rita e não perguntou nada. Diz que não se deve esperar o sol baixar.', ['A menina me deu troco a mais, e eu guardei no bolso. Não perguntei. Hoje a venda não abriu, e eu fiquei lá na porta, contando.', LATE]],
      ['Ela me deu farinha de graça. A Rita! Eu levei, criatura. Levei e não perguntei nada.', 'Aquele bicho rosa teria tirado a coisa dela. Mas tem que ser na pessoa certa. Na mão errada ele foge.']],
  },
};
export { NAMES };
