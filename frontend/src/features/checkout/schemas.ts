import { z } from 'zod'

export const PAY_NOW_TOKEN = 'tok_success'
export const FAILED_PAYMENT_TOKEN = 'tok_fail'

export const checkoutSchema = z.object({
  fullName: z.string().trim().min(1, 'Full name is required').max(100),
  line1: z.string().trim().min(1, 'Address is required').max(200),
  line2: z.string().trim().max(200),
  city: z.string().trim().min(1, 'City is required').max(100),
  postalCode: z.string().trim().min(1, 'Postal code is required').max(20),
  country: z
    .string()
    .trim()
    .regex(/^[A-Za-z]{2}$/, 'Use a 2-letter country code, for example US'),
  paymentToken: z.enum([PAY_NOW_TOKEN, FAILED_PAYMENT_TOKEN]),
})

export type CheckoutValues = z.infer<typeof checkoutSchema>

export const ADDRESS_FIELDS = [
  'fullName',
  'line1',
  'line2',
  'city',
  'postalCode',
  'country',
] as const
