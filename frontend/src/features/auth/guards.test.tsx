import { screen } from '@testing-library/react'
import {
  admin,
  anonymous,
  customer,
  renderGuarded,
} from '@/test/renderWithAuth'

describe('RequireAuth', () => {
  it('redirects anonymous users to the login page', () => {
    renderGuarded('auth', anonymous, '/admin')
    expect(screen.getByText('Login page')).toBeInTheDocument()
  })

  it('renders the page for signed-in users', () => {
    renderGuarded('auth', customer, '/admin')
    expect(screen.getByText('Secret area')).toBeInTheDocument()
  })

  it('shows a skeleton while the session is restored', () => {
    renderGuarded('auth', { status: 'loading', user: null }, '/admin')
    expect(screen.getByLabelText('Loading')).toBeInTheDocument()
  })
})

describe('RequireAdmin', () => {
  it('redirects anonymous users to the login page', () => {
    renderGuarded('admin', anonymous, '/admin')
    expect(screen.getByText('Login page')).toBeInTheDocument()
  })

  it('blocks customers with an access denied message', () => {
    renderGuarded('admin', customer, '/admin')
    expect(screen.getByRole('alert')).toHaveTextContent('Access denied')
    expect(screen.queryByText('Secret area')).not.toBeInTheDocument()
  })

  it('lets admins through', () => {
    renderGuarded('admin', admin, '/admin')
    expect(screen.getByText('Secret area')).toBeInTheDocument()
  })
})
