import apiClient from '../utils/request'

export interface Payment {
  id: number
  paymentNo: string
  customerId: number
  customerName: string
  amount: number
  paymentDate: string
  paymentMethod: string
  referenceNo?: string
  remark?: string
  orderPayments: OrderPayment[]
}

export interface OrderPayment {
  orderId: number
  orderNo: string
  amount: number
}

export interface CreatePaymentDto {
  customerId: number
  amount: number
  paymentDate: string
  paymentMethod: string
  referenceNo?: string
  remark?: string
  allocations?: {
    orderId: number
    amount: number
  }[]
}

export const paymentApi = {
  getPayments(customerId?: number) {
    return apiClient.get<Payment[]>('/payments', { params: { customerId } })
  },

  getPayment(id: number) {
    return apiClient.get<Payment>(`/payments/${id}`)
  },

  createPayment(data: CreatePaymentDto) {
    return apiClient.post<Payment>('/payments', data)
  },

  allocatePayment(paymentId: number, allocations: { orderId: number; amount: number }[]) {
    return apiClient.post<Payment>(`/payments/${paymentId}/allocate`, allocations)
  }
}
