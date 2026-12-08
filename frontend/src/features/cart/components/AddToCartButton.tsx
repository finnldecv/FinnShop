import { ShoppingCart } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { cartErrorMessage, useAddToCart } from '../api/cartApi'

export function AddToCartButton({
  productId,
  name,
  stockQuantity,
  size = 'default',
  className,
}: {
  productId: string
  name: string
  stockQuantity: number | string
  size?: 'default' | 'sm'
  className?: string
}) {
  const add = useAddToCart()
  const outOfStock = Number(stockQuantity) <= 0

  if (outOfStock)
    return (
      <Button size={size} className={className} disabled>
        Out of stock
      </Button>
    )

  return (
    <Button
      size={size}
      className={className}
      disabled={add.isPending}
      onClick={() =>
        add.mutate(
          { productId, quantity: 1, stockQuantity },
          {
            onSuccess: () =>
              toast.success('Added to cart', { description: name }),
            onError: (error) => toast.error(cartErrorMessage(error)),
          },
        )
      }
    >
      <ShoppingCart className="h-4 w-4" aria-hidden="true" />
      {add.isPending ? 'Adding…' : 'Add to cart'}
    </Button>
  )
}
