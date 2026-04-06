<template>
  <div class="payments-page">
    <div class="page-header">
      <h2>收款管理</h2>
      <el-button type="primary" @click="showCreateDialog = true">新建收款</el-button>
    </div>

    <el-card class="table-card">
      <el-table :data="payments" v-loading="loading" style="width: 100%">
        <el-table-column prop="paymentNo" label="收款单号" width="180" />
        <el-table-column prop="customerName" label="客户" width="150" />
        <el-table-column prop="amount" label="金额" width="100">
          <template #default="{ row }">¥{{ row.amount.toFixed(2) }}</template>
        </el-table-column>
        <el-table-column prop="paymentDate" label="收款日期" width="120">
          <template #default="{ row }">
            {{ new Date(row.paymentDate).toLocaleDateString() }}
          </template>
        </el-table-column>
        <el-table-column prop="paymentMethod" label="支付方式" width="100" />
        <el-table-column prop="referenceNo" label="参考号" width="150" />
        <el-table-column label="已分配" width="100">
          <template #default="{ row }">
            ¥{{ row.orderPayments.reduce((sum, op) => sum + op.amount, 0).toFixed(2) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="200">
          <template #default="{ row }">
            <el-button size="small" @click="viewPayment(row)">详情</el-button>
            <el-button 
              size="small" 
              type="primary" 
              @click="allocatePayment(row)"
            >
              分配
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 新建收款对话框 -->
    <el-dialog v-model="showCreateDialog" title="新建收款" width="600px">
      <el-form :model="createForm" label-width="100px">
        <el-form-item label="客户 ID" required>
          <el-input-number v-model="createForm.customerId" :min="1" style="width: 100%" />
        </el-form-item>
        <el-form-item label="金额" required>
          <el-input-number v-model="createForm.amount" :min="0.01" :precision="2" style="width: 100%" />
        </el-form-item>
        <el-form-item label="收款日期" required>
          <el-date-picker 
            v-model="createForm.paymentDate" 
            type="date" 
            placeholder="选择日期" 
            style="width: 100%" 
          />
        </el-form-item>
        <el-form-item label="支付方式">
          <el-select v-model="createForm.paymentMethod" style="width: 100%">
            <el-option label="现金" value="Cash" />
            <el-option label="银行转账" value="BankTransfer" />
            <el-option label="微信" value="WeChat" />
            <el-option label="支付宝" value="Alipay" />
          </el-select>
        </el-form-item>
        <el-form-item label="参考号">
          <el-input v-model="createForm.referenceNo" placeholder="银行流水号等" />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="createForm.remark" type="textarea" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showCreateDialog = false">取消</el-button>
        <el-button type="primary" @click="createPayment">确定</el-button>
      </template>
    </el-dialog>

    <!-- 分配收款对话框 -->
    <el-dialog v-model="showAllocateDialog" title="分配收款到订单" width="800px">
      <div v-if="selectedPayment">
        <p>收款单号：{{ selectedPayment.paymentNo }}</p>
        <p>客户：{{ selectedPayment.customerName }}</p>
        <p>总金额：¥{{ selectedPayment.amount.toFixed(2) }}</p>
        <p>已分配：¥{{ allocatedAmount.toFixed(2) }}</p>
        <p>剩余可分配：¥{{ remainingAmount.toFixed(2) }}</p>
        
        <el-divider>待分配订单</el-divider>
        
        <el-table :data="unpaidOrders" border>
          <el-table-column prop="orderNo" label="订单号" width="150" />
          <el-table-column prop="outstandingAmount" label="未付金额" width="100">
            <template #default="{ row }">¥{{ row.outstandingAmount.toFixed(2) }}</template>
          </el-table-column>
          <el-table-column label="分配金额" width="200">
            <template #default="{ row }">
              <el-input-number 
                v-model="allocationMap[row.id]" 
                :min="0" 
                :max="row.outstandingAmount"
                :precision="2"
                :step="100"
                style="width: 150px"
              />
            </template>
          </el-table-column>
        </el-table>

        <div style="margin-top: 20px; text-align: right">
          <strong>本次分配总额：¥{{ totalAllocation.toFixed(2) }}</strong>
        </div>
      </div>
      <template #footer>
        <el-button @click="showAllocateDialog = false">取消</el-button>
        <el-button type="primary" @click="submitAllocation">确定分配</el-button>
      </template>
    </el-dialog>

    <!-- 收款详情对话框 -->
    <el-dialog v-model="showDetailDialog" title="收款详情" width="600px">
      <el-descriptions :column="1" border v-if="selectedPayment">
        <el-descriptions-item label="收款单号">{{ selectedPayment.paymentNo }}</el-descriptions-item>
        <el-descriptions-item label="客户">{{ selectedPayment.customerName }}</el-descriptions-item>
        <el-descriptions-item label="金额">¥{{ selectedPayment.amount.toFixed(2) }}</el-descriptions-item>
        <el-descriptions-item label="收款日期">
          {{ new Date(selectedPayment.paymentDate).toLocaleDateString() }}
        </el-descriptions-item>
        <el-descriptions-item label="支付方式">{{ selectedPayment.paymentMethod }}</el-descriptions-item>
        <el-descriptions-item label="参考号">{{ selectedPayment.referenceNo || '-' }}</el-descriptions-item>
      </el-descriptions>
      
      <el-divider>分配明细</el-divider>
      <el-table :data="selectedPayment?.orderPayments || []" border>
        <el-table-column prop="orderNo" label="订单号" />
        <el-table-column prop="amount" label="分配金额">
          <template #default="{ row }">¥{{ row.amount.toFixed(2) }}</template>
        </el-table-column>
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { paymentApi, type Payment, type CreatePaymentDto } from '../api/payment'
import { orderApi, type Order } from '../api/order'

const loading = ref(false)
const payments = ref<Payment[]>([])
const showCreateDialog = ref(false)
const showAllocateDialog = ref(false)
const showDetailDialog = ref(false)
const selectedPayment = ref<Payment | null>(null)
const unpaidOrders = ref<Order[]>([])
const allocationMap = ref<Record<number, number>>({})

const createForm = reactive<CreatePaymentDto>({
  customerId: 1,
  amount: 0,
  paymentDate: new Date().toISOString(),
  paymentMethod: 'Cash',
  referenceNo: '',
  remark: ''
})

const allocatedAmount = computed(() => {
  if (!selectedPayment.value) return 0
  return selectedPayment.value.orderPayments.reduce((sum, op) => sum + op.amount, 0)
})

const remainingAmount = computed(() => {
  if (!selectedPayment.value) return 0
  return selectedPayment.value.amount - allocatedAmount.value
})

const totalAllocation = computed(() => {
  return Object.values(allocationMap.value).reduce((sum, val) => sum + val, 0)
})

const loadPayments = async () => {
  loading.value = true
  try {
    payments.value = await paymentApi.getPayments()
  } catch (error) {
    ElMessage.error('加载收款列表失败')
  } finally {
    loading.value = false
  }
}

const createPayment = async () => {
  try {
    const data: CreatePaymentDto = {
      ...createForm,
      paymentDate: new Date(createForm.paymentDate as any).toISOString()
    }
    await paymentApi.createPayment(data)
    ElMessage.success('收款创建成功')
    showCreateDialog.value = false
    loadPayments()
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '创建失败')
  }
}

const viewPayment = async (payment: Payment) => {
  try {
    selectedPayment.value = await paymentApi.getPayment(payment.id)
    showDetailDialog.value = true
  } catch (error) {
    ElMessage.error('加载收款详情失败')
  }
}

const allocatePayment = async (payment: Payment) => {
  try {
    selectedPayment.value = await paymentApi.getPayment(payment.id)
    // 加载未付清的订单
    const orders = await orderApi.getOrders({ status: 'Confirmed' })
    unpaidOrders.value = orders.filter(o => o.outstandingAmount > 0)
    
    // 初始化分配映射
    allocationMap.value = {}
    unpaidOrders.value.forEach(o => {
      allocationMap.value[o.id] = 0
    })
    
    showAllocateDialog.value = true
  } catch (error) {
    ElMessage.error('加载订单失败')
  }
}

const submitAllocation = async () => {
  if (!selectedPayment.value) return
  
  const allocations = Object.entries(allocationMap.value)
    .filter(([_, amount]) => amount > 0)
    .map(([orderId, amount]) => ({
      orderId: Number(orderId),
      amount
    }))
  
  if (allocations.length === 0) {
    ElMessage.warning('请输入分配金额')
    return
  }
  
  if (totalAllocation.value > remainingAmount.value) {
    ElMessage.error('分配总额超过可分配金额')
    return
  }
  
  try {
    await paymentApi.allocatePayment(selectedPayment.value.id, allocations)
    ElMessage.success('分配成功')
    showAllocateDialog.value = false
    loadPayments()
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '分配失败')
  }
}

onMounted(() => {
  loadPayments()
})
</script>

<style scoped>
.payments-page {
  padding: 20px;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.table-card {
  min-height: 400px;
}
</style>
