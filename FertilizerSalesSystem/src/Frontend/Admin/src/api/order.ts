import apiClient from '../utils/request'

export interface Order {
  id: number
  orderNo: string
  customerId: number
  customerName: string
  salesPersonId?: number
  salesPersonName?: string
  orderDate: string
  totalAmount: number
  paidAmount: number
  outstandingAmount: number
  paymentStatus: string
  orderStatus: string
  isCreditSale: boolean
  dueDate?: string
  remark?: string
  items: OrderItem[]
}

export interface OrderItem {
  id: number
  productSkuId: number
  productSkuCode: string
  productName: string
  specification: string
  quantity: number
  unitPrice: number
  subtotal: number
  inventoryBatchId?: number
  batchNo?: string
}

export interface CreateOrderDto {
  customerId: number
  salesPersonId?: number
  isCreditSale: boolean
  dueDate?: string
  remark?: string
  items: {
    productSkuId: number
    quantity: number
    unitPrice: number
  }[]
}

export const orderApi = {
  getOrders(params?: { customerId?: number; salesPersonId?: number; status?: string }) {
    return apiClient.get<Order[]>('/orders', { params })
  },

  getOrder(id: number) {
    return apiClient.get<Order>(`/orders/${id}`)
  },

  createOrder(data: CreateOrderDto) {
    return apiClient.post<Order>('/orders', data)
  },

  confirmOrder(id: number) {
    return apiClient.post<Order>(`/orders/${id}/confirm`)
  },

  deliverOrder(id: number, batchIds: number[]) {
    return apiClient.post<Order>(`/orders/${id}/deliver`, batchIds)
  },

  applyPayment(orderId: number, paymentId: number, amount: number) {
    return apiClient.post<Order>(`/orders/${orderId}/payments/${paymentId}`, amount)
  }
}
