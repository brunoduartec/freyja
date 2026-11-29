# Contrato do documento de encaixe

Arquivo JSON local com schemaVersion=1, id, revision, generationId, character, clip, prop, bone, localPosition, localRotation e localScale.

IDs Unity usam GUID e file ID em texto. Bone combina RightHand com caminho confirmado pelo manifesto. Vetores são finitos e escala positiva. Quaternion XYZW é finito, não nulo e normalizado ao salvar. Atualização exige revisão e geração correspondentes.

O importador valida todas as referências antes de aplicar na instância temporária. Falha não altera a instância. A ferramenta não grava cena principal ou assets persistentes.
