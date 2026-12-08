import { useEffect, useState, type ReactNode } from 'react'
import { refreshSession, subscribeSession } from '@/lib/api'
import { AuthContext, type AuthState } from './AuthContext'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>({
    status: 'loading',
    user: null,
  })

  useEffect(() => {
    const unsubscribe = subscribeSession((session) =>
      setState(
        session
          ? { status: 'authenticated', user: session.user }
          : { status: 'anonymous', user: null },
      ),
    )
    // Restore the session from the refresh cookie. A failed refresh clears the session.
    void refreshSession()
    return unsubscribe
  }, [])

  return <AuthContext.Provider value={state}>{children}</AuthContext.Provider>
}
