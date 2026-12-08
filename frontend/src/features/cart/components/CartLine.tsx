import { AlertTriangle, Trash2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Price } from '@/features/catalog/components/Price'
import { ProductImage } from '@/features/catalog/components/ProductImage'
import { maxQuantityFor } from '../api/cartApi'
import type { CartItem } from '../types'
import { QuantityStepper } from './QuantityStepper'

export function CartLine({
  item,
  busy,
  onQuantityChange,
  onRemove,
}: {
  item: CartItem
  busy: boolean
  onQuantityChange: (quantity: number) => void
  onRemove: () => void
}) {
  const available = item.isAvailable
  const image = item.imagePath ? `/uploads/${item.imagePath}` : null

  return (
    <li className="flex gap-4 py-4">
      <div className="w-20 shrink-0 sm:w-24">
        <ProductImage src={image} alt={item.name} />
      </div>
      <div className="min-w-0 flex-1 space-y-2">
        <div className="flex items-start justify-between gap-2">
          <div className="min-w-0">
            <Link
              to={`/products/${item.slug}`}
              className="line-clamp-2 font-semibold hover:underline"
            >
              {item.name}
            </Link>
            <p className="text-sm text-muted-foreground">
              <Price value={item.unitPrice} className="font-normal" /> each
            </p>
          </div>
          {available && <Price value={item.lineTotal} />}
        </div>

        {available ? (
          <div className="flex items-center justify-between gap-2">
            <QuantityStepper
              label={item.name}
              value={Number(item.quantity)}
              max={maxQuantityFor(item.availableStock)}
              disabled={busy}
              onChange={onQuantityChange}
            />
            <RemoveButton name={item.name} busy={busy} onRemove={onRemove} />
          </div>
        ) : (
          <div className="flex items-center justify-between gap-2">
            <p
              role="alert"
              className="flex items-center gap-1 text-sm text-state-warning"
            >
              <AlertTriangle className="h-4 w-4 shrink-0" aria-hidden="true" />
              This item is unavailable. Remove it to check out.
            </p>
            <RemoveButton name={item.name} busy={busy} onRemove={onRemove} />
          </div>
        )}
      </div>
    </li>
  )
}

function RemoveButton({
  name,
  busy,
  onRemove,
}: {
  name: string
  busy: boolean
  onRemove: () => void
}) {
  return (
    <Button
      type="button"
      variant="ghost"
      size="icon"
      aria-label={`Remove ${name} from cart`}
      disabled={busy}
      onClick={onRemove}
    >
      <Trash2 className="h-5 w-5" />
    </Button>
  )
}
