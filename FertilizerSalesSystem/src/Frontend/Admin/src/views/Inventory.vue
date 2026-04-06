<template>
  <div class="inventory-page">
    <el-tabs v-model="activeTab">
      <!-- 入库管理 -->
      <el-tab-pane label="入库管理" name="inbound">
        <el-card>
          <el-button type="primary" @click="showInboundDialog = true">
            <el-icon><Plus /></el-icon> 新增入库单
          </el-button>

          <el-table :data="batches" v-loading="loading" style="margin-top: 16px">
            <el-table-column prop="id" label="ID" width="80" />
            <el-table-column prop="batchNo" label="批次号" width="150" />
            <el-table-column prop="productSkuCode" label="SKU 编码" width="120" />
            <el-table-column label="生产日期" width="120">
              <template #default="{ row }">{{ formatDate(row.productionDate) }}</template>
            </el-table-column>
            <el-table-column label="有效期至" width="120">
              <template #default="{ row }">{{ row.expiryDate ? formatDate(row.expiryDate) : '-' }}</template>
            </el-table-column>
            <el-table-column label="初始数量" width="100">
              <template #default="{ row }">{{ row.initialQuantity }}</template>
            </el-table-column>
            <el-table-column label="当前库存" width="100">
              <template #default="{ row }">
                <span :style="{ color: row.currentQuantity > 0 ? 'green' : 'red' }">
                  {{ row.currentQuantity }}
                </span>
              </template>
            </el-table-column>
            <el-table-column prop="warehouseLocation" label="库位" min-width="150" />
          </el-table>
        </el-card>
      </el-tab-pane>

      <!-- 出入库记录 -->
      <el-tab-pane label="出入库记录" name="transactions">
        <el-card>
          <el-select v-model="transactionTypeFilter" placeholder="交易类型" clearable style="width: 150px" @change="loadTransactions">
            <el-option label="入库" value="Purchase" />
            <el-option label="出库" value="Sale" />
            <el-option label="退货" value="Return" />
            <el-option label="调整" value="Adjustment" />
          </el-select>

          <el-table :data="transactions" v-loading="loading" style="margin-top: 16px">
            <el-table-column prop="id" label="ID" width="80" />
            <el-table-column label="批次号" width="150">
              <template #default="{ row }">{{ row.inventoryBatch?.batchNo }}</template>
            </el-table-column>
            <el-table-column label="产品" min-width="150">
              <template #default="{ row }">
                {{ row.inventoryBatch?.productSku?.product?.name }} - {{ row.inventoryBatch?.productSku?.skuCode }}
              </template>
            </el-table-column>
            <el-table-column label="数量变化" width="100">
              <template #default="{ row }">
                <span :style="{ color: row.quantityChange > 0 ? 'green' : 'red' }">
                  {{ row.quantityChange > 0 ? '+' : '' }}{{ row.quantityChange }}
                </span>
              </template>
            </el-table-column>
            <el-table-column label="交易类型" width="100">
              <template #default="{ row }">
                <el-tag :type="getTransactionTypeTag(row.transactionType)">
                  {{ getTransactionTypeLabel(row.transactionType) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="remark" label="备注" min-width="200" show-overflow-tooltip />
            <el-table-column label="时间" width="160">
              <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
            </el-table-column>
          </el-table>
        </el-card>
      </el-tab-pane>
    </el-tabs>

    <!-- 入库对话框 -->
    <el-dialog v-model="showInboundDialog" title="新增入库单" width="500px" @close="resetInboundForm">
      <el-form ref="inboundFormRef" :model="inboundForm" :rules="inboundRules" label-width="120px">
        <el-form-item label="产品 SKU" prop="productSkuId">
          <el-select v-model="inboundForm.productSkuId" placeholder="请选择产品 SKU" style="width: 100%" @change="onSkuChange">
            <el-option
              v-for="sku in allSkus"
              :key="sku.id"
              :label="`${sku.productName} - ${sku.skuCode} (${sku.specification})`"
              :value="sku.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="批次号" prop="batchNo">
          <el-input v-model="inboundForm.batchNo" placeholder="请输入批次号" />
        </el-form-item>
        <el-form-item label="生产日期" prop="productionDate">
          <el-date-picker v-model="inboundForm.productionDate" type="date" placeholder="选择生产日期" style="width: 100%" />
        </el-form-item>
        <el-form-item label="有效期至">
          <el-date-picker v-model="inboundForm.expiryDate" type="date" placeholder="选择有效期" style="width: 100%" />
        </el-form-item>
        <el-form-item label="入库数量" prop="quantity">
          <el-input-number v-model="inboundForm.quantity" :min="1" :step="1" style="width: 100%" />
        </el-form-item>
        <el-form-item label="单位成本" prop="unitCost">
          <el-input-number v-model="inboundForm.unitCost" :min="0" :precision="2" :step="0.1" style="width: 100%" />
        </el-form-item>
        <el-form-item label="库位" prop="warehouseLocation">
          <el-input v-model="inboundForm.warehouseLocation" placeholder="如：A 区 -01 货架" />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="inboundForm.remark" type="textarea" placeholder="请输入备注" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showInboundDialog = false">取消</el-button>
        <el-button type="primary" @click="submitInbound" :loading="submitting">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { Plus } from '@element-plus/icons-vue'
import { inventoryApi, type InventoryBatch, type InventoryTransaction, type CreateInventoryInboundDto } from '@/api/inventory'
import { productApi, type ProductSku } from '@/api/product'

const activeTab = ref('inbound')
const loading = ref(false)
const submitting = ref(false)
const batches = ref<InventoryBatch[]>([])
const transactions = ref<InventoryTransaction[]>([])
const allSkus = ref<ProductSku[]>([])
const showInboundDialog = ref(false)
const transactionTypeFilter = ref('')

const inboundForm = reactive<CreateInventoryInboundDto>({
  productSkuId: 0,
  batchNo: '',
  productionDate: new Date().toISOString().split('T')[0],
  expiryDate: undefined,
  quantity: 0,
  warehouseLocation: '',
  unitCost: 0,
  remark: ''
})

const inboundRules = {
  productSkuId: [{ required: true, message: '请选择产品 SKU', trigger: 'change' }],
  batchNo: [{ required: true, message: '请输入批次号', trigger: 'blur' }],
  productionDate: [{ required: true, message: '请选择生产日期', trigger: 'change' }],
  quantity: [{ required: true, message: '请输入入库数量', trigger: 'blur' }],
  unitCost: [{ required: true, message: '请输入单位成本', trigger: 'blur' }],
  warehouseLocation: [{ required: true, message: '请输入库位', trigger: 'blur' }]
}

const inboundFormRef = ref()

const loadBatches = async () => {
  loading.value = true
  try {
    const res = await inventoryApi.getBatches()
    batches.value = res.data
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载失败')
  } finally {
    loading.value = false
  }
}

const loadTransactions = async () => {
  loading.value = true
  try {
    const params: any = {}
    if (transactionTypeFilter.value) params.transactionType = transactionTypeFilter.value
    const res = await inventoryApi.getTransactions(params)
    transactions.value = res.data
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载失败')
  } finally {
    loading.value = false
  }
}

const loadAllSkus = async () => {
  try {
    const res = await productApi.getProducts()
    allSkus.value = res.data.flatMap(p => p.skus)
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载 SKU 失败')
  }
}

const resetInboundForm = () => {
  inboundForm.productSkuId = 0
  inboundForm.batchNo = ''
  inboundForm.productionDate = new Date().toISOString().split('T')[0]
  inboundForm.expiryDate = undefined
  inboundForm.quantity = 0
  inboundForm.warehouseLocation = ''
  inboundForm.unitCost = 0
  inboundForm.remark = ''
  inboundFormRef.value?.clearValidate()
}

const onSkuChange = () => {
  // 可以在这里根据 SKU 自动填充一些默认值
}

const submitInbound = async () => {
  if (!inboundFormRef.value) return
  
  await inboundFormRef.value.validate(async (valid: boolean) => {
    if (!valid) return
    
    submitting.value = true
    try {
      const data: CreateInventoryInboundDto = {
        ...inboundForm,
        productionDate: new Date(inboundForm.productionDate).toISOString(),
        expiryDate: inboundForm.expiryDate ? new Date(inboundForm.expiryDate).toISOString() : undefined
      }
      
      await inventoryApi.createInbound(data)
      ElMessage.success('入库成功')
      
      showInboundDialog.value = false
      resetInboundForm()
      loadBatches()
      loadTransactions()
    } catch (error: any) {
      ElMessage.error(error.response?.data?.message || '入库失败')
    } finally {
      submitting.value = false
    }
  })
}

const formatDate = (dateStr: string) => {
  return new Date(dateStr).toLocaleDateString('zh-CN')
}

const formatDateTime = (dateStr: string) => {
  return new Date(dateStr).toLocaleString('zh-CN')
}

const getTransactionTypeLabel = (type: string) => {
  const map: Record<string, string> = {
    Purchase: '入库',
    Sale: '出库',
    Return: '退货',
    Adjustment: '调整'
  }
  return map[type] || type
}

const getTransactionTypeTag = (type: string) => {
  const map: Record<string, any> = {
    Purchase: 'success',
    Sale: 'warning',
    Return: 'info',
    Adjustment: 'danger'
  }
  return map[type] || ''
}

onMounted(() => {
  loadBatches()
  loadTransactions()
  loadAllSkus()
})
</script>

<style scoped>
.inventory-page {
  padding: 20px;
}
</style>
