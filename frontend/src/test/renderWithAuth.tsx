import { render } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { AuthContext, type AuthState } from '@/features/auth/AuthContext'
import { RequireAdmin, RequireAuth } from '@/features/auth/guards'

export const customer: AuthState = {
  status: 'authenticated',
  user: {
    id: '1',
    email: 'c@example.com',
    fullName: 'Casey',
    roles: ['Customer'],
  },
}
export const admin: AuthState = {
  status: 'authenticated',
  user: { id: '2', email: 'a@example.com', fullName: 'Ada', roles: ['Admin'] },
}
export const anonymous: AuthState = { status: 'anonymous', user: null }

export function renderGuarded(
  guard: 'auth' | 'admin',
  auth: AuthState,
  path: string,
) {
  return render(
    <AuthContext.Provider value={auth}>
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route path="/login" element={<p>Login page</p>} />
          <Route
            element={guard === 'admin' ? <RequireAdmin /> : <RequireAuth />}
          >
            <Route path="/admin" element={<p>Secret area</p>} />
          </Route>
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}
