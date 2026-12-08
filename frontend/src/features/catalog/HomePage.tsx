import { useMetaDescription } from '@/hooks/useMetaDescription'
import { Link } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { useCategories, useProducts } from './api/catalogApi'
import { ProductGrid, ProductGridSkeleton } from './components/ProductGrid'
import { EmptyState, ErrorState } from './components/ViewStates'

const HOME_PRODUCTS = 8

export default function HomePage() {
  useDocumentTitle('')
  useMetaDescription(
    'Browse the latest products across every category at FinnShop.',
  )
  const categories = useCategories()
  const products = useProducts({ sort: 'newest', pageSize: HOME_PRODUCTS })

  return (
    <div className="space-y-10">
      <section className="py-8 text-center">
        <h1 className="text-3xl sm:text-4xl">
          Everything you need, in one shop
        </h1>
        <p className="mt-2 text-muted-foreground">
          Browse the latest products across every category.
        </p>
        <Button asChild className="mt-4">
          <Link to="/products">Shop all products</Link>
        </Button>
      </section>

      <section aria-labelledby="categories-heading" className="space-y-3">
        <h2 id="categories-heading" className="text-xl">
          Categories
        </h2>
        {categories.isError ? (
          <ErrorState
            message="Categories could not be loaded."
            onRetry={() => categories.refetch()}
          />
        ) : (
          <ul className="flex flex-wrap gap-2">
            {categories.isPending
              ? Array.from({ length: 5 }, (_, i) => (
                  <li
                    key={i}
                    className="h-9 w-24 animate-pulse rounded-md bg-bg-surface"
                    aria-hidden="true"
                  />
                ))
              : categories.data.map((category) => (
                  <li key={category.id}>
                    <Button asChild variant="outline" size="sm">
                      <Link to={`/products?category=${category.slug}`}>
                        {category.name}
                      </Link>
                    </Button>
                  </li>
                ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="newest-heading" className="space-y-3">
        <h2 id="newest-heading" className="text-xl">
          Newest products
        </h2>
        {products.isError ? (
          <ErrorState onRetry={() => products.refetch()} />
        ) : !products.data ? (
          <ProductGridSkeleton />
        ) : products.data.items.length === 0 ? (
          <EmptyState title="No products found" />
        ) : (
          <ProductGrid products={products.data.items} />
        )}
      </section>
    </div>
  )
}
