import { Skeleton } from '@/components/ui/skeleton'
import { ProductCard } from './ProductCard'
import type { Product } from '../types'

const GRID = 'grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-4'

export function ProductGrid({
  products,
  headingLevel,
}: {
  products: Product[]
  headingLevel?: 'h2' | 'h3'
}) {
  return (
    <ul className={GRID}>
      {products.map((product) => (
        <li key={product.id}>
          <ProductCard product={product} headingLevel={headingLevel} />
        </li>
      ))}
    </ul>
  )
}

export function ProductGridSkeleton({ count = 8 }: { count?: number }) {
  return (
    <div
      className={GRID}
      role="status"
      aria-busy="true"
      aria-label="Loading products"
    >
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className="space-y-3 rounded-lg border border-border p-3">
          <Skeleton className="aspect-square w-full" />
          <Skeleton className="h-3 w-1/3" />
          <Skeleton className="h-4 w-3/4" />
          <Skeleton className="h-4 w-1/4" />
        </div>
      ))}
    </div>
  )
}
