import { useMemo, useSyncExternalStore } from 'react'
import {
  getGuestCartRaw,
  parseGuestCart,
  subscribeGuestCart,
} from './guestCartStorage'

/** The guest cart lines from localStorage, kept in sync across components and tabs. */
export function useGuestLines() {
  const raw = useSyncExternalStore(
    subscribeGuestCart,
    getGuestCartRaw,
    () => null,
  )
  return useMemo(() => parseGuestCart(raw), [raw])
}
