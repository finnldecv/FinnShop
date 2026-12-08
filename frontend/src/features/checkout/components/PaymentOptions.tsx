import type { UseFormRegisterReturn } from 'react-hook-form'
import { FAILED_PAYMENT_TOKEN, PAY_NOW_TOKEN } from '../schemas'

const OPTIONS = [
  { value: PAY_NOW_TOKEN, label: 'Pay now (test)', devOnly: false },
  {
    value: FAILED_PAYMENT_TOKEN,
    label: 'Simulate failed payment',
    devOnly: true,
  },
]

/** Mock payment: no card data is collected, only a test token is sent. */
export function PaymentOptions({
  field,
}: {
  field: UseFormRegisterReturn<'paymentToken'>
}) {
  return (
    <fieldset className="space-y-2">
      <legend className="mb-2 text-sm font-semibold">Payment</legend>
      {OPTIONS.filter((o) => !o.devOnly || import.meta.env.DEV).map((o) => (
        <label key={o.value} className="flex items-center gap-2 text-sm">
          <input
            type="radio"
            value={o.value}
            className="accent-primary"
            {...field}
          />
          {o.label}
        </label>
      ))}
    </fieldset>
  )
}
