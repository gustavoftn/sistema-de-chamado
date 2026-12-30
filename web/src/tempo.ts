import type { Resumo } from './tipos'

const formato = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
export const dataHora = (iso: string) => formato.format(new Date(iso))

function duracao(ms: number) {
  const min = Math.max(1, Math.round(Math.abs(ms) / 60000))
  if (min < 60) return `${min} min`
  const horas = Math.floor(min / 60)
  if (horas < 48) return min % 60 ? `${horas} h ${min % 60} min` : `${horas} h`
  return `${Math.floor(horas / 24)} dias`
}

/** Quanto do prazo já foi usado, e o texto que explica isso. */
export function situacaoPrazo(c: Resumo, agora = Date.now()) {
  const prazo = Date.parse(c.prazo)
  const inicio = Date.parse(c.abertoEm)
  if (c.resolvidoEm) {
    const fim = Date.parse(c.resolvidoEm)
    return {
      usado: Math.min(100, ((fim - inicio) / (prazo - inicio)) * 100),
      tom: fim > prazo ? 'atrasado' : 'feito',
      texto: fim > prazo ? `Resolvido ${duracao(fim - prazo)} após o prazo` : 'Resolvido no prazo',
    }
  }
  const usado = Math.min(100, ((agora - inicio) / (prazo - inicio)) * 100)
  if (agora > prazo) return { usado: 100, tom: 'atrasado', texto: `Atrasado há ${duracao(agora - prazo)}` }
  return { usado, tom: usado > 75 ? 'atencao' : 'ok', texto: `Faltam ${duracao(prazo - agora)}` }
}
