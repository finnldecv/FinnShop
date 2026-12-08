import { memo } from 'react'
import { Link } from 'react-router-dom'
import { AddToCartButton } from '@/features/cart/components/AddToCartButton'
import { Price } from './Price'
import { ProductImage } from './ProductImage'
import { StockBadge } from './StockBadge'
import type { Product } from '../types'

/** `headingLevel` follows the page: `h2` under a page title, `h3` under a section heading. */
export const ProductCard = memo(function ProductCard({
  product,
  headingLevel: Heading = 'h3',
}: {
  product: Product
  headingLevel?: 'h2' | 'h3'
}) {
  const outOfStock = Number(product.stockQuantity) <= 0
  return (
    <div className="group flex flex-col rounded-lg border border-border p-3 transition-colors hover:bg-bg-surface">
      <Link to={`/products/${product.slug}`} className="block">
        <ProductImage src={product.imageUrl} alt="" />
        <div className="mt-3 space-y-1">
          <p className="text-xs text-muted-foreground">
            {product.categoryName}
          </p>
          <Heading className="line-clamp-2 text-sm font-semibold group-hover:underline">
            {product.name}
          </Heading>
          <div className="flex items-center justify-between gap-2">
            <Price value={product.price} />
            {outOfStock && <StockBadge quantity={product.stockQuantity} />}
          </div>
        </div>
      </Link>
      <AddToCartButton
        productId={product.id}
        name={product.name}
        stockQuantity={product.stockQuantity}
        size="sm"
        className="mt-3 w-full"
      />
    </div>
  )
})
