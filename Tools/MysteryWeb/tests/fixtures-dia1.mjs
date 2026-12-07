// Grafo e texto mínimos do Dia 1: 4 pistas (E01 lugar, E02 depoimento via present com pré-requisito, E03 observação de pessoa,
// E04 depoimento falso fora das conclusões), 1 afirmação falsa (galo-causa) e 1 conclusão; 1 reação de Mostrar (present sem efeitos).
export function graphMini() {
  return {
    case: 'dia1-teste',
    evidence: [
      {id: 'E01', text: 'Aviso', nature: 'observation', source: 'galpao', access: 'explore', origin_id: 'O-aviso', requires: []},
      {id: 'E02', text: 'Visto', nature: 'testimony', source: 'nuno', access: 'talk', origin_id: 'O-nuno', requires: ['E01'], via: 'present', presentEvidence: 'E01', reliability: 'true'},
      {id: 'E03', text: 'Tira azul', nature: 'observation', source: 'ivo', access: 'explore', origin_id: 'O-tira', requires: [], signOf: 'ivo'},
      {id: 'E04', text: 'Ivo culpa o galo', nature: 'testimony', source: 'ivo', access: 'talk', origin_id: 'O-ivo-galo', requires: [], reliability: 'belief', role: 'trap'},
    ],
    claims: [
      {id: 'galo-causa', true: false, refutedBy: ['E01'], assertedBy: ['E04']},
    ],
    conclusions: [
      {id: 'C1', text: 'Ivo foi marcado para partir', alternatives: [['E01', 'E02'], ['E03']]},
    ],
  };
}

export function textMini() {
  const person = (name, x, y) => ({name, profile: `Perfil de ${name}`, position: {x, y}});
  return {
    meta: {id: 'dia1-teste', title: 'Teste do Dia 1', introduction: 'Chegada', question: 'Quem parte?', opening: 'Abertura do teste'},
    characters: {
      artur: person('Artur Marçal', .5, .8),
      ivo: person('Ivo', .4, .6),
      nuno: person('Nuno', .3, .5),
      raul: person('Raul', .2, .4),
      lidia: person('Lídia', .6, .4),
      marina: person('Marina', .7, .4),
    },
    places: {galpao: {kind: 'place', label: 'Galpão do cais', point: {x: .45, y: .85}}},
    evidence: {
      E01: {title: 'Aviso de embarque', description: 'Aviso no galpão', interaction: {title: 'Ler o aviso', lines: [{speaker: 'Observação', text: 'Aviso afixado.'}]}, author_proposal: false},
      E02: {title: 'Visto de Nuno', description: 'Nuno confirma o visto', interaction: {title: 'Mostrar o aviso a Nuno', lines: [{speaker: 'Nuno', text: 'Eu registrei.'}, {speaker: 'Nuno', text: 'O visto confirma o aviso.'}]}, author_proposal: true},
      E03: {title: 'Tira azul', description: 'Tira azul na manga de Ivo', interaction: {title: 'Observar Ivo', lines: [{speaker: 'Observação', text: 'Uma tira azul na manga.'}]}, author_proposal: false},
      E04: {title: 'Ivo e o galo', description: 'Ivo culpa o galo', interaction: {title: 'Perguntar a Ivo sobre o galo', lines: [{speaker: 'Ivo', text: 'Foi o galo que cantou.'}]}, author_proposal: true},
    },
    flavor: [
      {id: 'talk-lidia', characterId: 'lidia', title: 'Falar com Lídia', lines: [{speaker: 'Lídia', text: 'Bom dia.'}], author_proposal: false},
    ],
    reactions: [
      {id: 'show-e03-nuno', characterId: 'nuno', presentEvidence: 'E03', title: 'Mostrar a Nuno a tira', lines: [{speaker: 'Nuno', text: 'Isso não prova o visto.'}], author_proposal: true},
    ],
    claims: {
      'galo-causa': {text: 'O galo causa a partida.'},
    },
    conclusions: {
      C1: {text: 'Ivo foi marcado para partir porque a vila escolheu quem sai', conclusion: 'Fim do caderno de teste'},
    },
  };
}
