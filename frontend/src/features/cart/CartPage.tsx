import { Link, useNavigate } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { useAuth } from '@/features/auth/useAuth'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { toast } from 'sonner'
import {
  cartErrorMessage,
  useCart,
  useClearCart,
  useRemoveCartItem,
  useUpdateCartItem,
} from './api/cartApi'
import { CartLine } from './components/CartLine'
import { CartSummary } from './components/CartSummary'

export function EmptyCart() {
  return (
    <div className="rounded-lg border border-dashed border-border py-12 text-center">
      <p className="font-semibold">Your cart is empty</p>
      <p className="mt-1 text-sm text-muted-foreground">
        Add something you like and it will show up here.
      </p>
      <Button asChild className="mt-4">
        <Link to="/products">Browse products</Link>
      </Button>
    </div>
  )
}

function CartSkeleton() {
  return (
    <div
      className="grid gap-8 lg:grid-cols-[1fr_20rem]"
      role="status"
      aria-busy="true"
      aria-label="Loading cart"
    >
      <div className="space-y-4">
        {[0, 1, 2].map((i) => (
          <Skeleton key={i} className="h-28 w-full" />
        ))}
      </div>
      <Skeleton className="h-48 w-full" />
    </div>
  )
}

export default function CartPage() {
  useDocumentTitle('Your cart')
  const { status } = useAuth()
  const navigate = useNavigate()
  const { cart, isLoading, isError, refetch } = useCart()
  const update = useUpdateCartItem()
  const remove = useRemoveCartItem()
  const clear = useClearCart()
  const busy = update.isPending || remove.isPending || clear.isPending

  const onError = (error: unknown) => toast.error(cartErrorMessage(error))

  function checkout() {
    if (status === 'authenticated') navigate('/checkout')
    else
      navigate('/login', {
        state: { from: { pathname: '/checkout' } },
      })
  }

  let body
  if (isError && !cart) body = <ErrorState onRetry={refetch} />
  else if (isLoading || !cart) body = <CartSkeleton />
  else if (cart.items.length === 0) body = <EmptyCart />
  else {
    const hasUnavailable = cart.items.some((item) => !item.isAvailable)
    body = (
      <div className="grid items-start gap-8 lg:grid-cols-[1fr_20rem]">
        <div>
          <ul className="divide-y divide-border border-y border-border">
            {cart.items.map((item) => (
              <CartLine
                key={item.productId}
                item={item}
                busy={busy}
                onQuantityChange={(quantity) =>
                  update.mutate(
                    { productId: item.productId, quantity },
                    { onError },
                  )
                }
                onRemove={() =>
                  remove.mutate({ productId: item.productId }, { onError })
                }
              />
            ))}
          </ul>
          <Button
            variant="ghost"
            size="sm"
            className="mt-2"
            disabled={busy}
            onClick={() => clear.mutate(undefined, { onError })}
          >
            Clear cart
          </Button>
        </div>
        <div className="lg:sticky lg:top-6">
          <CartSummary
            cart={cart}
            hasUnavailable={hasUnavailable}
            onCheckout={checkout}
          />
        </div>
      </div>
    )
  }

  return (
    <div className="space-y-6">
      <h1 className="text-3xl">Your cart</h1>
      {body}
    </div>
  )
}
