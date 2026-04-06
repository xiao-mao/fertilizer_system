<template>
  <div class="orders-page">
    <div class="page-header">
      <h2>订单列表</h2>
      <el-button type="primary" @click="goToCreate">新建订单</el-button>
    </div>

    <el-card class="filter-card">
      <el-form :inline="true" :model="filterForm">
        <el-form-item label="客户">
          <el-input v-model="filterForm.customerId" placeholder="客户 ID" clearable />
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="filterForm.status" placeholder="请选择" clearable>
            <el-option label="待确认" value="Pending" />
            <el-option label="已确认" value="Confirmed" />
            <el-option label="已发货" value="Delivered" />
            <el-option label="已完成" value="Completed" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="loadOrders">查询</el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <el-card class="table-card">
      <el-table :data="orders" v-loading="loading" style="width: 100%">
        <el-table-column prop="orderNo" label="订单号" width="180" />
        <el-table-column prop="customerName" label="客户" width="150" />
        <el-table-column prop="salesPersonName" label="业务员" width="100" />
        <el-table-column prop="totalAmount" label="总金额" width="100" />
        <el-table-column prop="paidAmount" label="已付" width="100" />
        <el-table-column prop="outstandingAmount" label="未付" width="100" />
        <el-table-column prop="paymentStatus" label="支付状态" width="100">
          <template #default="{ row }">
            <el-tag :type="getPaymentStatusType(row.paymentStatus)">
              {{ getPaymentStatusText(row.paymentStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="orderStatus" label="订单状态" width="100">
          <template #default="{ row }">
            <el-tag :type="getOrderStatusType(row.orderStatus)">
              {{ getOrderStatusText(row.orderStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="isCreditSale" label="赊销" width="80">
          <template #default="{ row }">
            <el-tag :type="row.isCreditSale ? 'warning' : 'success'">
              {{ row.isCreditSale ? '是' : '否' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="orderDate" label="订单日期" width="160">
          <template #default="{ row }">
            {{ new Date(row.orderDate).toLocaleDateString() }}
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="200">
          <template #default="{ row }">
            <el-button size="small" @click="viewOrder(row)">详情</el-button>
            <el-button 
              v-if="row.orderStatus === 'Pending'" 
              size="small" 
              type="primary" 
              @click="confirmOrder(row)"
            >
              确认
            </el-button>
            <el-button 
              v-if="row.orderStatus === 'Confirmed'" 
              size="small" 
              type="success" 
              @click="deliverOrder(row)"
            >
              发货
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 订单详情对话框 -->
    <el-dialog v-model="detailVisible" title="订单详情" width="800px">
      <el-descriptions :column="2" border v-if="selectedOrder">
        <el-descriptions-item label="订单号">{{ selectedOrder.orderNo }}</el-descriptions-item>
        <el-descriptions-item label="客户">{{ selectedOrder.customerName }}</el-descriptions-item>
        <el-descriptions-item label="总金额">¥{{ selectedOrder.totalAmount.toFixed(2) }}</el-descriptions-item>
        <el-descriptions-item label="已付">¥{{ selectedOrder.paidAmount.toFixed(2) }}</el-descriptions-item>
        <el-descriptions-item label="未付">¥{{ selectedOrder.outstandingAmount.toFixed(2) }}</el-descriptions-item>
        <el-descriptions-item label="赊销">{{ selectedOrder.isCreditSale ? '是' : '否' }}</el-descriptions-item>
      </el-descriptions>
      
      <el-divider>订单明细</el-divider>
      <el-table :data="selectedOrder?.items || []" border>
        <el-table-column prop="productName" label="产品" />
        <el-table-column prop="specification" label="规格" />
        <el-table-column prop="quantity" label="数量" />
        <el-table-column prop="unitPrice" label="单价" />
        <el-table-column prop="subtotal" label="小计" />
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { orderApi, type Order } from '../api/order'

const loading = ref(false)
const orders = ref<Order[]>([])
const detailVisible = ref(false)
const selectedOrder = ref<Order | null>(null)

const filterForm = reactive({
  customerId: undefined as number | undefined,
  status: undefined as string | undefined
})

const loadOrders = async () => {
  loading.value = true
  try {
    const params: any = {}
    if (filterForm.customerId) params.customerId = filterForm.customerId
    if (filterForm.status) params.status = filterForm.status
    orders.value = await orderApi.getOrders(params)
  } catch (error) {
    ElMessage.error('加载订单失败')
  } finally {
    loading.value = false
  }
}

const goToCreate = () => {
  // router.push('/orders/create')
  ElMessage.info('跳转到新建订单页面')
}

const viewOrder = async (order: Order) => {
  try {
    selectedOrder.value = await orderApi.getOrder(order.id)
    detailVisible.value = true
  } catch (error) {
    ElMessage.error('加载订单详情失败')
  }
}

const confirmOrder = async (order: Order) => {
  try {
    await orderApi.confirmOrder(order.id)
    ElMessage.success('订单已确认')
    loadOrders()
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '确认失败')
  }
}

const deliverOrder = async (order: Order) => {
  ElMessage.info('发货功能需要选择批次，待实现')
}

const getPaymentStatusType = (status: string) => {
  const map: Record<string, any> = {
    'Unpaid': 'danger',
    'PartiallyPaid': 'warning',
    'Paid': 'success'
  }
  return map[status] || 'info'
}

const getPaymentStatusText = (status: string) => {
  const map: Record<string, string> = {
    'Unpaid': '未支付',
    'PartiallyPaid': '部分支付',
    'Paid': '已支付'
  }
  return map[status] || status
}

const getOrderStatusType = (status: string) => {
  const map: Record<string, any> = {
    'Pending': 'info',
    'Confirmed': 'primary',
    'Delivered': 'success',
    'Completed': 'success'
  }
  return map[status] || 'info'
}

const getOrderStatusText = (status: string) => {
  const map: Record<string, string> = {
    'Pending': '待确认',
    'Confirmed': '已确认',
    'Delivered': '已发货',
    'Completed': '已完成'
  }
  return map[status] || status
}

onMounted(() => {
  loadOrders()
})
</script>

<style scoped>
.orders-page {
  padding: 20px;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.filter-card {
  margin-bottom: 20px;
}

.table-card {
  min-height: 400px;
}
</style>
