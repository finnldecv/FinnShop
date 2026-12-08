import { z } from 'zod'

export const MAX_IMAGE_BYTES = 2 * 1024 * 1024
export const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const

/** Checked in the browser for a friendly message; the server checks again. */
export function validateImage(file: File): string | null {
  if (!(IMAGE_TYPES as readonly string[]).includes(file.type))
    return 'Use a JPEG, PNG, or WebP image.'
  if (file.size > MAX_IMAGE_BYTES) return 'The image must be 2 MB or smaller.'
  return null
}

// Number inputs are kept as text in the form and converted on submit, so the
// user can type freely and the messages stay ours.
export const productSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'Name is required')
    .max(200, 'Name is too long'),
  categoryId: z.string().min(1, 'Choose a category'),
  description: z.string().trim().max(4000, 'Description is too long'),
  price: z
    .string()
    .trim()
    .regex(/^\d+(\.\d{1,2})?$/, 'Enter a price such as 19.99')
    .refine((value) => Number(value) > 0, 'Price must be greater than 0'),
  stockQuantity: z
    .string()
    .trim()
    .regex(/^\d+$/, 'Enter a whole number, 0 or more'),
  isActive: z.boolean(),
})

export type ProductFormValues = z.infer<typeof productSchema>

export const PRODUCT_FIELDS = [
  'name',
  'categoryId',
  'description',
  'price',
  'stockQuantity',
] as const
