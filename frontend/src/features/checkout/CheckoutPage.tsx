import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate, useNavigate } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { useCart } from '@/features/cart/api/cartApi'
import { FormField } from '@/features/auth/FormField'
import { useAuth } from '@/features/auth/useAuth'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import { useCreateOrder } from './api/checkoutApi'
import { CheckoutError } from './components/CheckoutError'
import { OrderSummary } from './components/OrderSummary'
import { PaymentOptions } from './components/PaymentOptions'
import {
  ADDRESS_FIELDS,
  checkoutSchema,
  PAY_NOW_TOKEN,
  type CheckoutValues,
} from './schemas'

/** Server field names look like `ShippingAddress.PostalCode`; match the last part. */
function fieldFor(key: string) {
  const name = key.split('.').pop()!.toLowerCase()
  return ADDRESS_FIELDS.find((f) => f.toLowerCase() === name)
}

export default function CheckoutPage() {
  useDocumentTitle('Checkout')
  const navigate = useNavigate()
  const { user } = useAuth()
  const { cart, isLoading, isError, refetch } = useCart()
  const createOrder = useCreateOrder()
  const [submitError, setSubmitError] = useState<unknown>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<CheckoutValues>({
    resolver: zodResolver(checkoutSchema),
    defaultValues: {
      fullName: user?.fullName ?? '',
      line1: '',
      line2: '',
      city: '',
      postalCode: '',
      country: '',
      paymentToken: PAY_NOW_TOKEN,
    },
  })

  const onSubmit = handleSubmit((values) => {
    setSubmitError(null)
    createOrder.mutate(values, {
      onSuccess: (order) =>
        navigate(`/orders/${order.id}/confirmation`, { replace: true }),
      onError: (error) => {
        let matched = false
        if (error instanceof ApiError && error.status === 400) {
          for (const [key, messages] of Object.entries(error.fieldErrors)) {
            const field = fieldFor(key)
            if (field && messages[0]) {
              setError(field, { message: messages[0] })
              matched = true
            }
          }
        }
        if (!matched) setSubmitError(error)
      },
    })
  })

  if (isError && !cart)
    return (
      <div className="space-y-6">
        <h1 className="text-3xl">Checkout</h1>
        <ErrorState onRetry={refetch} />
      </div>
    )
  if (isLoading || !cart)
    return (
      <div
        className="space-y-4"
        role="status"
        aria-busy="true"
        aria-label="Loading checkout"
      >
        <Skeleton className="h-9 w-1/3" />
        <Skeleton className="h-64 w-full" />
      </div>
    )
  // After an order is placed the cart is emptied; do not bounce to the cart
  // while heading to the confirmation page.
  if (cart.items.length === 0 && !createOrder.isSuccess)
    return <Navigate to="/cart" replace />

  const pending = createOrder.isPending
  return (
    <div className="space-y-6">
      <h1 className="text-3xl">Checkout</h1>
      <form
        onSubmit={onSubmit}
        noValidate
        className="grid items-start gap-8 lg:grid-cols-[1fr_22rem]"
      >
        <Card>
          <CardHeader>
            <CardTitle className="text-lg">Shipping address</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            <FormField
              id="fullName"
              label="Full name"
              autoComplete="name"
              error={errors.fullName?.message}
              {...register('fullName')}
            />
            <FormField
              id="line1"
              label="Address line 1"
              autoComplete="address-line1"
              error={errors.line1?.message}
              {...register('line1')}
            />
            <FormField
              id="line2"
              label="Address line 2 (optional)"
              autoComplete="address-line2"
              error={errors.line2?.message}
              {...register('line2')}
            />
            <div className="grid gap-4 sm:grid-cols-2">
              <FormField
                id="city"
                label="City"
                autoComplete="address-level2"
                error={errors.city?.message}
                {...register('city')}
              />
              <FormField
                id="postalCode"
                label="Postal code"
                autoComplete="postal-code"
                error={errors.postalCode?.message}
                {...register('postalCode')}
              />
            </div>
            <FormField
              id="country"
              label="Country (2-letter code)"
              autoComplete="country"
              maxLength={2}
              error={errors.country?.message}
              {...register('country')}
            />
            <PaymentOptions field={register('paymentToken')} />
          </CardContent>
        </Card>

        <div className="space-y-4 lg:sticky lg:top-6">
          <OrderSummary cart={cart} />
          {submitError !== null && <CheckoutError error={submitError} />}
          <Button type="submit" className="w-full" disabled={pending}>
            {pending ? 'Placing order…' : 'Place order'}
          </Button>
        </div>
      </form>
    </div>
  )
}
