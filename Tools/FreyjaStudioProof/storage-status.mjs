// Spec 153: a pasta dos perfis de interação sobrevive a reinícios do container só se for um mount do host.
// `mountinfo` é o texto de /proc/self/mountinfo; `path` é o diretório dos perfis.
// Sem mount próprio (camada do container) ou com tmpfs/ramfs (memória) devolve false.
export function persistentMount(mountinfo, path) {
  for (const line of String(mountinfo).split("\n")) {
    const [left, right] = line.split(" - ");
    const fields = left?.split(" ");
    if (!right || !fields || fields[4] !== path) continue;
    return !["tmpfs", "ramfs"].includes(right.split(" ")[0]);
  }
  return false;
}
