import { useMetaDescription } from '@/hooks/useMetaDescription'
import { useCallback } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useCategories, useProducts } from './api/catalogApi'
import { Pagination } from './components/Pagination'
import { ProductFilters, type FilterValues } from './components/ProductFilters'
import { ProductGrid, ProductGridSkeleton } from './components/ProductGrid'
import { EmptyState, ErrorState } from './components/ViewStates'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { PAGE_SIZE, isSortValue } from './types'

export default function ProductsPage() {
  useDocumentTitle('Products')
  useMetaDescription('Search and filter every product in the FinnShop catalog.')
  const [searchParams, setSearchParams] = useSearchParams()

  const sortParam = searchParams.get('sort')
  const values: FilterValues = {
    search: searchParams.get('search') ?? '',
    category: searchParams.get('category') ?? '',
    sort: isSortValue(sortParam) ? sortParam : 'newest',
  }
  const page = Math.max(1, Number(searchParams.get('page')) || 1)

  const setParams = useCallback(
    (patch: Record<string, string | null>) => {
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          for (const [key, value] of Object.entries(patch)) {
            if (value) next.set(key, value)
            else next.delete(key)
          }
          return next
        },
        { replace: false },
      )
    },
    [setSearchParams],
  )

  const onChange = useCallback(
    (patch: Partial<FilterValues>) => {
      const next: Record<string, string | null> = { page: null } // any filter change goes back to page 1
      if (patch.search !== undefined) next.search = patch.search || null
      if (patch.category !== undefined) next.category = patch.category || null
      if (patch.sort !== undefined)
        next.sort = patch.sort === 'newest' ? null : patch.sort
      setParams(next)
    },
    [setParams],
  )

  const clear = () => setSearchParams({})

  const categories = useCategories()
  const products = useProducts({ ...values, page, pageSize: PAGE_SIZE })

  const data = products.data
  const pageCount = data ? Math.ceil(Number(data.totalCount) / PAGE_SIZE) : 0

  return (
    <div className="space-y-6">
      <h1 className="text-2xl">Products</h1>
      <ProductFilters
        values={values}
        categories={categories.data ?? []}
        onChange={onChange}
        onClear={clear}
      />

      {categories.isError && (
        <p role="alert" className="text-sm text-state-error">
          Categories could not be loaded.{' '}
          <button
            type="button"
            className="underline"
            onClick={() => void categories.refetch()}
          >
            Try again
          </button>
        </p>
      )}

      {products.isError ? (
        <ErrorState onRetry={() => products.refetch()} />
      ) : !data ? (
        <ProductGridSkeleton />
      ) : data.items.length === 0 ? (
        <EmptyState
          title="No products found"
          action={{ label: 'Clear filters', onClick: clear }}
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {Number(data.totalCount)}{' '}
            {Number(data.totalCount) === 1 ? 'result' : 'results'}
          </p>
          <ProductGrid products={data.items} headingLevel="h2" />
          <Pagination
            page={page}
            pageCount={pageCount}
            onPageChange={(next) =>
              setParams({ page: next > 1 ? String(next) : null })
            }
          />
        </>
      )}
    </div>
  )
}
