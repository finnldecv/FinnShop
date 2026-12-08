import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { OrderPageBody } from './OrderDetailPage'

export default function OrderConfirmationPage() {
  useDocumentTitle('Order confirmed')
  return <OrderPageBody confirmation />
}
