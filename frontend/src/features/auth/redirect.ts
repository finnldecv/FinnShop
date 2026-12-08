import type { Location } from 'react-router-dom'

/** The page the user was sent away from, or the home page. */
export function getReturnPath(state: unknown): string {
  const from = (state as { from?: Partial<Location> } | null)?.from
  if (
    !from?.pathname ||
    !from.pathname.startsWith('/') ||
    from.pathname.startsWith('//')
  )
    return '/'
  return `${from.pathname}${from.search ?? ''}${from.hash ?? ''}`
}
