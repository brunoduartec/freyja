// Grafo e texto mínimos do Dia 1: 3 pistas (E01 lugar, E02 depoimento com pré-requisito, E03 observação de pessoa) e 1 conclusão.
export function graphMini() {
  return {
    case: 'dia1-teste',
    evidence: [
      {id: 'E01', text: 'Aviso', nature: 'observation', source: 'galpao', access: 'explore', origin_id: 'O-aviso', requires: []},
      {id: 'E02', text: 'Visto', nature: 'testimony', source: 'nuno', access: 'talk', origin_id: 'O-nuno', requires: ['E01']},
      {id: 'E03', text: 'Tira azul', nature: 'observation', source: 'ivo', access: 'explore', origin_id: 'O-tira', requires: []},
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
      E02: {title: 'Visto de Nuno', description: 'Nuno confirma o visto', interaction: {title: 'Ouvir Nuno', lines: [{speaker: 'Nuno', text: 'Eu registrei.'}, {speaker: 'Nuno', text: 'O visto confirma o aviso.'}]}, author_proposal: true},
      E03: {title: 'Tira azul', description: 'Tira azul na manga de Ivo', interaction: {title: 'Observar Ivo', lines: [{speaker: 'Observação', text: 'Uma tira azul na manga.'}]}, author_proposal: false},
    },
    flavor: [
      {id: 'talk-lidia', characterId: 'lidia', title: 'Falar com Lídia', lines: [{speaker: 'Lídia', text: 'Bom dia.'}], author_proposal: false},
    ],
    conclusions: {
      C1: {text: 'Ivo foi marcado para partir porque a vila escolheu quem sai', conclusion: 'Fim do caderno de teste'},
    },
  };
}
