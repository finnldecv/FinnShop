import { useMetaDescription } from '@/hooks/useMetaDescription'
import { Link, useParams } from 'react-router-dom'
import { Skeleton } from '@/components/ui/skeleton'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import { AddToCartButton } from '@/features/cart/components/AddToCartButton'
import { useProduct } from './api/catalogApi'
import { Price } from './components/Price'
import { ProductImage } from './components/ProductImage'
import { StockBadge } from './components/StockBadge'
import { EmptyState, ErrorState } from './components/ViewStates'

export default function ProductDetailPage() {
  const { slug } = useParams()
  const query = useProduct(slug)
  const product = query.data
  const notFound = query.error instanceof ApiError && query.error.status === 404

  useDocumentTitle(
    product?.name ?? (notFound ? 'Product not found' : 'Product'),
  )

  useMetaDescription(product?.description ?? '')

  if (notFound)
    return (
      <div className="space-y-4">
        <EmptyState title="Product not found" />
        <p className="text-center">
          <Link to="/products" className="text-primary underline">
            Browse all products
          </Link>
        </p>
      </div>
    )

  if (query.isError) return <ErrorState onRetry={() => query.refetch()} />

  if (!product)
    return (
      <div
        className="grid gap-8 md:grid-cols-2"
        role="status"
        aria-busy="true"
        aria-label="Loading product"
      >
        <Skeleton className="aspect-square w-full" />
        <div className="space-y-4">
          <Skeleton className="h-4 w-1/4" />
          <Skeleton className="h-8 w-3/4" />
          <Skeleton className="h-6 w-1/4" />
          <Skeleton className="h-24 w-full" />
        </div>
      </div>
    )

  return (
    <div className="space-y-4">
      <nav aria-label="Breadcrumb" className="text-sm text-muted-foreground">
        <Link to="/products" className="hover:underline">
          Products
        </Link>
        {' / '}
        <Link
          to={`/products?category=${product.categorySlug}`}
          className="hover:underline"
        >
          {product.categoryName}
        </Link>
      </nav>
      <div className="grid gap-8 md:grid-cols-2">
        <ProductImage src={product.imageUrl} alt={product.name} />
        <div className="space-y-4">
          <h1 className="text-3xl">{product.name}</h1>
          <Price value={product.price} className="text-2xl" />
          <div>
            <StockBadge quantity={product.stockQuantity} />
          </div>
          <AddToCartButton
            productId={product.id}
            name={product.name}
            stockQuantity={product.stockQuantity}
            className="w-full sm:w-auto"
          />
          <p className="whitespace-pre-line text-muted-foreground">
            {product.description}
          </p>
        </div>
      </div>
    </div>
  )
}
