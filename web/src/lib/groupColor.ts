/**
 * Cor fixa de cada grupo, escolhida pelo id (não muda de um mês para o outro nem ao renomear).
 * Tons médios e suaves: servem de marcador, sem disputar com as cores de situação (atrasado, pago...).
 */
// Em ordem alternada: grupos criados em sequência (ids vizinhos) caem em cores bem diferentes.
const palette = [
  '#6366f1', // índigo
  '#ec4899', // rosa
  '#0ea5e9', // azul-céu
  '#a855f7', // roxo
  '#64748b', // ardósia
  '#06b6d4', // ciano
  '#d946ef', // fúcsia
  '#3b82f6', // azul
]
// Sem vermelho, âmbar/laranja e verde: são as cores de atrasado, vence logo e pago/entrada.

export function groupColor(groupId: number) {
  return palette[Math.abs(groupId) % palette.length]
}
