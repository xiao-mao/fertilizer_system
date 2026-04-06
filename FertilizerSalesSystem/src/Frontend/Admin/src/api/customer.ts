import apiClient from '../utils/request'

export interface Customer {
  id: number
  name: string
  contactPerson: string
  phone: string
  address?: string
  creditLimit: number
  outstandingBalance: number
  isActive: boolean
  availableCredit: number
}

export interface CreateCustomerDto {
  name: string
  contactPerson: string
  phone: string
  address?: string
  creditLimit: number
}

export interface UpdateCustomerDto {
  name?: string
  contactPerson?: string
  phone?: string
  address?: string
  creditLimit?: number
  isActive: boolean
}

export const customerApi = {
  getCustomers(params?: { isActive?: boolean; searchKeyword?: string }) {
    return apiClient.get<Customer[]>('/customers', { params })
  },

  getCustomer(id: number) {
    return apiClient.get<Customer>(`/customers/${id}`)
  },

  createCustomer(data: CreateCustomerDto) {
    return apiClient.post<Customer>('/customers', data)
  },

  updateCustomer(id: number, data: UpdateCustomerDto) {
    return apiClient.put<Customer>(`/customers/${id}`, data)
  },

  deleteCustomer(id: number) {
    return apiClient.delete<Customer>(`/customers/${id}`)
  },

  adjustCreditLimit(id: number, newCreditLimit: number) {
    return apiClient.put<Customer>(`/customers/${id}/credit-limit`, newCreditLimit)
  }
}
