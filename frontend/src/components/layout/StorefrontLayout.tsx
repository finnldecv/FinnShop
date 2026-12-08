import {
  LogOut,
  Package,
  Search,
  ShieldCheck,
  ShoppingBag,
  User,
} from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Link, Outlet, useNavigate, useSearchParams } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Input } from '@/components/ui/input'
import { useLogoutMutation } from '@/features/auth/api/authApi'
import { useAuth } from '@/features/auth/useAuth'
import { CartLink } from '@/features/cart/components/CartLink'

function AccountMenu() {
  const { status, user, isAdmin } = useAuth()
  const navigate = useNavigate()
  const logout = useLogoutMutation()

  if (status === 'loading')
    return <div className="h-9 w-9" aria-hidden="true" />

  if (!user) {
    return (
      <Button asChild size="sm">
        <Link to="/login">Sign in</Link>
      </Button>
    )
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="icon" aria-label="Account menu">
          <User className="h-5 w-5" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuLabel className="font-normal">
          <span className="block font-semibold">{user.fullName}</span>
          <span className="block text-xs text-muted-foreground">
            {user.email}
          </span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={() => navigate('/orders')}>
          <Package className="h-4 w-4" /> Orders
        </DropdownMenuItem>
        {isAdmin && (
          <DropdownMenuItem onSelect={() => navigate('/admin')}>
            <ShieldCheck className="h-4 w-4" /> Admin
          </DropdownMenuItem>
        )}
        <DropdownMenuItem
          onSelect={() =>
            logout.mutate(undefined, { onSuccess: () => navigate('/') })
          }
        >
          <LogOut className="h-4 w-4" /> Sign out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function NavbarSearch() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const urlSearch = searchParams.get('search') ?? ''
  const [text, setText] = useState(urlSearch)

  const [seen, setSeen] = useState(urlSearch)
  if (seen !== urlSearch) {
    setSeen(urlSearch)
    setText(urlSearch)
  }

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    const term = text.trim()
    navigate(
      term ? `/products?search=${encodeURIComponent(term)}` : '/products',
    )
  }

  return (
    <form
      role="search"
      onSubmit={onSubmit}
      className="relative ml-auto min-w-0 flex-1 sm:max-w-md"
    >
      <Search
        className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
        aria-hidden="true"
      />
      <Input
        type="search"
        placeholder="Search products"
        aria-label="Search products"
        className="pl-9"
        value={text}
        onChange={(e) => setText(e.target.value)}
      />
    </form>
  )
}

export function StorefrontLayout() {
  return (
    <div className="flex min-h-screen flex-col">
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-50 focus:rounded-md focus:bg-background focus:px-3 focus:py-2 focus:text-sm focus:font-semibold focus:shadow-md"
      >
        Skip to main content
      </a>
      <header className="border-b border-border">
        <div className="mx-auto flex h-16 max-w-7xl items-center gap-3 px-4">
          <Link
            to="/"
            className="flex items-center gap-2 text-lg font-semibold"
          >
            <ShoppingBag className="h-5 w-5 text-primary" aria-hidden="true" />
            FinnShop
          </Link>
          <NavbarSearch />
          <CartLink />
          <AccountMenu />
        </div>
      </header>
      <main
        id="main-content"
        tabIndex={-1}
        className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 focus:outline-none"
      >
        <Outlet />
      </main>
      <footer className="border-t border-border bg-bg-surface">
        <div className="mx-auto max-w-7xl px-4 py-6 text-sm text-muted-foreground">
          © {new Date().getFullYear()} FinnShop
        </div>
      </footer>
    </div>
  )
}
