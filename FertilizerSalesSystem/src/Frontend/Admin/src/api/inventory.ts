import apiClient from '../utils/request'

export interface InventoryBatch {
  id: number
  productSkuId: number
  productSkuCode: string
  batchNo: string
  productionDate: string
  expiryDate?: string
  initialQuantity: number
  currentQuantity: number
  warehouseLocation: string
}

export interface InventoryTransaction {
  id: number
  inventoryBatchId: number
  quantityChange: number
  transactionType: string
  orderId?: number
  remark?: string
  createdAt: string
  createdBy: number
}

export interface CreateInventoryInboundDto {
  productSkuId: number
  batchNo: string
  productionDate: string
  expiryDate?: string
  quantity: number
  warehouseLocation: string
  unitCost: number
  remark?: string
}

export const inventoryApi = {
  getBatches(params?: { productSkuId?: number; hasStock?: boolean }) {
    return apiClient.get<InventoryBatch[]>('/inventory/batches', { params })
  },

  getBatch(id: number) {
    return apiClient.get<InventoryBatch>(`/inventory/batches/${id}`)
  },

  createInbound(data: CreateInventoryInboundDto) {
    return apiClient.post<InventoryBatch>('/inventory/inbound', data)
  },

  getTransactions(params?: { batchId?: number; transactionType?: string }) {
    return apiClient.get<InventoryTransaction[]>('/inventory/transactions', { params })
  }
}
