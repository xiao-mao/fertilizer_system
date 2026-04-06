<template>
  <div class="customers-page">
    <el-card>
      <div class="toolbar">
        <el-button type="primary" @click="showCreateDialog = true">
          <el-icon><Plus /></el-icon> 新增客户
        </el-button>
        <el-input
          v-model="searchKeyword"
          placeholder="搜索客户名称/联系人/电话"
          style="width: 300px; margin-left: 16px"
          clearable
          @clear="loadCustomers"
          @keyup.enter="loadCustomers"
        >
          <template #append>
            <el-button @click="loadCustomers">
              <el-icon><Search /></el-icon>
            </el-button>
          </template>
        </el-input>
        <el-select
          v-model="isActiveFilter"
          placeholder="状态筛选"
          style="width: 120px; margin-left: 16px"
          clearable
          @change="loadCustomers"
        >
          <el-option label="启用" :value="true" />
          <el-option label="禁用" :value="false" />
        </el-select>
      </div>

      <el-table :data="customers" v-loading="loading" style="margin-top: 16px">
        <el-table-column prop="id" label="ID" width="80" />
        <el-table-column prop="name" label="客户名称" min-width="150" />
        <el-table-column prop="contactPerson" label="联系人" width="120" />
        <el-table-column prop="phone" label="联系电话" width="130" />
        <el-table-column prop="address" label="地址" min-width="200" show-overflow-tooltip />
        <el-table-column label="信用额度" width="120">
          <template #default="{ row }">
            ¥{{ row.creditLimit.toFixed(2) }}
          </template>
        </el-table-column>
        <el-table-column label="当前欠款" width="120">
          <template #default="{ row }">
            <span :style="{ color: row.outstandingBalance > 0 ? 'red' : 'green' }">
              ¥{{ row.outstandingBalance.toFixed(2) }}
            </span>
          </template>
        </el-table-column>
        <el-table-column label="可用额度" width="120">
          <template #default="{ row }">
            <span :style="{ color: row.availableCredit < 0 ? 'red' : 'green' }">
              ¥{{ row.availableCredit.toFixed(2) }}
            </span>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="80">
          <template #default="{ row }">
            <el-tag :type="row.isActive ? 'success' : 'danger'">
              {{ row.isActive ? '启用' : '禁用' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="220" fixed="right">
          <template #default="{ row }">
            <el-button size="small" @click="handleEdit(row)">编辑</el-button>
            <el-button size="small" @click="showCreditDialog(row)">调整额度</el-button>
            <el-button size="small" type="danger" @click="handleDelete(row)" :disabled="!row.isActive">
              {{ row.isActive ? '禁用' : '删除' }}
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 新增/编辑对话框 -->
    <el-dialog
      v-model="showCreateDialog"
      :title="editingCustomer ? '编辑客户' : '新增客户'"
      width="500px"
      @close="resetForm"
    >
      <el-form ref="formRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="客户名称" prop="name">
          <el-input v-model="formData.name" placeholder="请输入客户名称" />
        </el-form-item>
        <el-form-item label="联系人" prop="contactPerson">
          <el-input v-model="formData.contactPerson" placeholder="请输入联系人姓名" />
        </el-form-item>
        <el-form-item label="联系电话" prop="phone">
          <el-input v-model="formData.phone" placeholder="请输入联系电话" />
        </el-form-item>
        <el-form-item label="地址" prop="address">
          <el-input v-model="formData.address" type="textarea" placeholder="请输入地址" />
        </el-form-item>
        <el-form-item label="信用额度" prop="creditLimit">
          <el-input-number v-model="formData.creditLimit" :min="0" :precision="2" :step="1000" style="width: 100%" />
        </el-form-item>
        <el-form-item v-if="editingCustomer" label="状态">
          <el-switch v-model="formData.isActive" active-text="启用" inactive-text="禁用" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showCreateDialog = false">取消</el-button>
        <el-button type="primary" @click="handleSubmit" :loading="submitting">确定</el-button>
      </template>
    </el-dialog>

    <!-- 调整信用额度对话框 -->
    <el-dialog v-model="showCreditAdjustDialog" title="调整信用额度" width="400px">
      <el-form label-width="100px">
        <el-form-item label="当前额度">
          ¥{{ currentCustomer?.creditLimit.toFixed(2) }}
        </el-form-item>
        <el-form-item label="当前欠款">
          <span :style="{ color: (currentCustomer?.outstandingBalance || 0) > 0 ? 'red' : 'green' }">
            ¥{{ currentCustomer?.outstandingBalance.toFixed(2) }}
          </span>
        </el-form-item>
        <el-form-item label="新额度" prop="newCreditLimit">
          <el-input-number
            v-model="newCreditLimit"
            :min="currentCustomer?.outstandingBalance || 0"
            :precision="2"
            :step="1000"
            style="width: 100%"
          />
        </el-form-item>
        <el-alert
          v-if="newCreditLimit < (currentCustomer?.outstandingBalance || 0)"
          type="warning"
          show-icon
          description="新信用额度不能低于当前欠款金额"
          style="margin-top: 8px"
        />
      </el-form>
      <template #footer>
        <el-button @click="showCreditAdjustDialog = false">取消</el-button>
        <el-button
          type="primary"
          @click="submitCreditLimit"
          :loading="submitting"
          :disabled="newCreditLimit < (currentCustomer?.outstandingBalance || 0)"
        >
          确定
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Search } from '@element-plus/icons-vue'
import { customerApi, type Customer, type CreateCustomerDto, type UpdateCustomerDto } from '@/api/customer'

const loading = ref(false)
const submitting = ref(false)
const customers = ref<Customer[]>([])
const searchKeyword = ref('')
const isActiveFilter = ref<boolean | undefined>(undefined)
const showCreateDialog = ref(false)
const showCreditAdjustDialog = ref(false)
const editingCustomer = ref<Customer | null>(null)
const currentCustomer = ref<Customer | null>(null)
const newCreditLimit = ref(0)

const formData = reactive<CreateCustomerDto & { isActive: boolean }>({
  name: '',
  contactPerson: '',
  phone: '',
  address: '',
  creditLimit: 0,
  isActive: true
})

const rules = {
  name: [{ required: true, message: '请输入客户名称', trigger: 'blur' }],
  contactPerson: [{ required: true, message: '请输入联系人', trigger: 'blur' }],
  phone: [{ required: true, message: '请输入联系电话', trigger: 'blur' }]
}

const formRef = ref()

const loadCustomers = async () => {
  loading.value = true
  try {
    const params: any = {}
    if (searchKeyword.value) params.searchKeyword = searchKeyword.value
    if (isActiveFilter.value !== undefined) params.isActive = isActiveFilter.value
    
    const res = await customerApi.getCustomers(params)
    customers.value = res.data
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载失败')
  } finally {
    loading.value = false
  }
}

const resetForm = () => {
  editingCustomer.value = null
  formData.name = ''
  formData.contactPerson = ''
  formData.phone = ''
  formData.address = ''
  formData.creditLimit = 0
  formData.isActive = true
  formRef.value?.clearValidate()
}

const handleEdit = (customer: Customer) => {
  editingCustomer.value = customer
  formData.name = customer.name
  formData.contactPerson = customer.contactPerson
  formData.phone = customer.phone
  formData.address = customer.address || ''
  formData.creditLimit = customer.creditLimit
  formData.isActive = customer.isActive
  showCreateDialog.value = true
}

const handleSubmit = async () => {
  if (!formRef.value) return
  
  await formRef.value.validate(async (valid: boolean) => {
    if (!valid) return
    
    submitting.value = true
    try {
      const data: any = { ...formData }
      if (!data.address) delete data.address
      
      if (editingCustomer.value) {
        await customerApi.updateCustomer(editingCustomer.value.id, data as UpdateCustomerDto)
        ElMessage.success('更新成功')
      } else {
        await customerApi.createCustomer(data as CreateCustomerDto)
        ElMessage.success('创建成功')
      }
      
      showCreateDialog.value = false
      resetForm()
      loadCustomers()
    } catch (error: any) {
      ElMessage.error(error.response?.data?.message || '操作失败')
    } finally {
      submitting.value = false
    }
  })
}

const showCreditDialog = (customer: Customer) => {
  currentCustomer.value = customer
  newCreditLimit.value = customer.creditLimit
  showCreditAdjustDialog.value = true
}

const submitCreditLimit = async () => {
  if (!currentCustomer.value) return
  
  submitting.value = true
  try {
    await customerApi.adjustCreditLimit(currentCustomer.value.id, newCreditLimit.value)
    ElMessage.success('额度调整成功')
    showCreditAdjustDialog.value = false
    loadCustomers()
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '调整失败')
  } finally {
    submitting.value = false
  }
}

const handleDelete = async (customer: Customer) => {
  try {
    await ElMessageBox.confirm(`确定要${customer.isActive ? '禁用' : '删除'}客户"${customer.name}"吗？`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    await customerApi.deleteCustomer(customer.id)
    ElMessage.success('操作成功')
    loadCustomers()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error.response?.data?.message || '操作失败')
    }
  }
}

onMounted(() => {
  loadCustomers()
})
</script>

<style scoped>
.customers-page {
  padding: 20px;
}

.toolbar {
  display: flex;
  align-items: center;
}
</style>

