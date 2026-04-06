import apiClient from '../utils/request'

export interface Product {
  id: number
  name: string
  code: string
  description?: string
  unitId: number
  unitName: string
  skus: ProductSku[]
}

export interface ProductSku {
  id: number
  productId: number
  productName: string
  skuCode: string
  specification: string
  price: number
  cost: number
  totalStock: number
}

export interface Unit {
  id: number
  name: string
  symbol: string
}

export interface CreateProductDto {
  name: string
  code: string
  description?: string
  unitId: number
  skus: {
    skuCode: string
    specification: string
    price: number
    cost: number
  }[]
}

export interface UpdateProductDto {
  name?: string
  description?: string
  unitId?: number
}

export interface CreateProductSkuDto {
  skuCode: string
  specification: string
  price: number
  cost: number
}

export interface UpdateProductSkuDto {
  specification?: string
  price?: number
  cost?: number
}

export const productApi = {
  getProducts(params?: { searchKeyword?: string; unitId?: number }) {
    return apiClient.get<Product[]>('/products', { params })
  },

  getProduct(id: number) {
    return apiClient.get<Product>(`/products/${id}`)
  },

  createProduct(data: CreateProductDto) {
    return apiClient.post<Product>('/products', data)
  },

  updateProduct(id: number, data: UpdateProductDto) {
    return apiClient.put<Product>(`/products/${id}`, data)
  },

  deleteProduct(id: number) {
    return apiClient.delete<Product>(`/products/${id}`)
  },

  createProductSku(productId: number, data: CreateProductSkuDto) {
    return apiClient.post<ProductSku>(`/products/${productId}/skus`, data)
  },

  updateProductSku(skuId: number, data: UpdateProductSkuDto) {
    return apiClient.put<ProductSku>(`/products/skus/${skuId}`, data)
  },

  deleteProductSku(skuId: number) {
    return apiClient.delete<ProductSku>(`/products/skus/${skuId}`)
  },

  getUnits() {
    return apiClient.get<Unit[]>('/products/units')
  }
}
