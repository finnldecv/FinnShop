export const CURRENCY = 'USD'

const formatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: CURRENCY,
})

export function formatPrice(value: number | string) {
  return formatter.format(Number(value))
}

const dateFormatter = new Intl.DateTimeFormat('en-US', { dateStyle: 'medium' })

export function formatDate(value: string) {
  return dateFormatter.format(new Date(value))
}
