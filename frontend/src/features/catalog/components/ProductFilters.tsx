import { Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import {
  SORT_OPTIONS,
  isSortValue,
  type Category,
  type SortValue,
} from '../types'

export const SEARCH_DEBOUNCE_MS = 300

export interface FilterValues {
  search: string
  category: string
  sort: SortValue
}

const SELECT_CLASS =
  'h-9 w-full rounded-md border border-input bg-background px-3 text-sm shadow-xs focus-visible:outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50'

export function ProductFilters({
  values,
  categories,
  onChange,
  onClear,
}: {
  values: FilterValues
  categories: Category[]
  onChange: (patch: Partial<FilterValues>) => void
  onClear: () => void
}) {
  const [searchText, setSearchText] = useState(values.search)
  const debounced = useDebouncedValue(searchText, SEARCH_DEBOUNCE_MS)

  // Push the debounced text to the URL.
  useEffect(() => {
    if (debounced !== values.search) onChange({ search: debounced })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [debounced])

  // Follow the URL when it changes elsewhere (navbar search, back button,
  // clear). A change equal to the debounced text is our own push; skip it so
  // typing is not overwritten.
  const [seenSearch, setSeenSearch] = useState(values.search)
  if (seenSearch !== values.search) {
    setSeenSearch(values.search)
    if (values.search !== debounced) setSearchText(values.search)
  }

  const hasFilters =
    values.search || values.category || values.sort !== 'newest'

  return (
    <div className="grid gap-3 sm:grid-cols-[1fr_12rem_12rem_auto] sm:items-end">
      <div className="space-y-1.5">
        <Label htmlFor="product-search">Search</Label>
        <div className="relative">
          <Search
            className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
            aria-hidden="true"
          />
          <Input
            id="product-search"
            type="search"
            placeholder="Search products"
            className="pl-9"
            value={searchText}
            onChange={(e) => setSearchText(e.target.value)}
          />
        </div>
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="product-category">Category</Label>
        <select
          id="product-category"
          className={SELECT_CLASS}
          value={values.category}
          onChange={(e) => onChange({ category: e.target.value })}
        >
          <option value="">All categories</option>
          {categories.map((category) => (
            <option key={category.id} value={category.slug}>
              {category.name}
            </option>
          ))}
        </select>
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="product-sort">Sort by</Label>
        <select
          id="product-sort"
          className={SELECT_CLASS}
          value={values.sort}
          onChange={(e) =>
            isSortValue(e.target.value) && onChange({ sort: e.target.value })
          }
        >
          {SORT_OPTIONS.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      </div>
      {hasFilters && (
        <Button variant="ghost" onClick={onClear}>
          Clear filters
        </Button>
      )}
    </div>
  )
}
