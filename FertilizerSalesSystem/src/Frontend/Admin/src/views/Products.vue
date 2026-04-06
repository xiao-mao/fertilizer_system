<template>
  <div class="products-page">
    <el-card>
      <div class="toolbar">
        <el-button type="primary" @click="showProductDialog = true">
          <el-icon><Plus /></el-icon> 新增产品
        </el-button>
        <el-input
          v-model="searchKeyword"
          placeholder="搜索产品名称/编码"
          style="width: 300px; margin-left: 16px"
          clearable
          @clear="loadProducts"
          @keyup.enter="loadProducts"
        >
          <template #append>
            <el-button @click="loadProducts">
              <el-icon><Search /></el-icon>
            </el-button>
          </template>
        </el-input>
      </div>

      <el-table :data="products" v-loading="loading" style="margin-top: 16px">
        <el-table-column prop="id" label="ID" width="80" />
        <el-table-column prop="code" label="产品编码" width="120" />
        <el-table-column prop="name" label="产品名称" min-width="150" />
        <el-table-column prop="description" label="描述" min-width="200" show-overflow-tooltip />
        <el-table-column prop="unitName" label="单位" width="80" />
        <el-table-column label="SKU 数量" width="100">
          <template #default="{ row }">
            {{ row.skus.length }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="220" fixed="right">
          <template #default="{ row }">
            <el-button size="small" @click="viewProduct(row)">详情</el-button>
            <el-button size="small" @click="editProduct(row)">编辑</el-button>
            <el-button size="small" type="danger" @click="deleteProduct(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 产品详情对话框 -->
    <el-dialog v-model="showDetailDialog" title="产品详情" width="800px">
      <el-descriptions :column="2" border v-if="currentProduct">
        <el-descriptions-item label="产品编码">{{ currentProduct.code }}</el-descriptions-item>
        <el-descriptions-item label="产品名称">{{ currentProduct.name }}</el-descriptions-item>
        <el-descriptions-item label="单位">{{ currentProduct.unitName }}</el-descriptions-item>
        <el-descriptions-item label="描述" :span="2">{{ currentProduct.description || '-' }}</el-descriptions-item>
      </el-descriptions>
      
      <el-divider>SKU 列表</el-divider>
      <el-table :data="currentProduct?.skus || []">
        <el-table-column prop="skuCode" label="SKU 编码" width="150" />
        <el-table-column prop="specification" label="规格" width="150" />
        <el-table-column label="售价" width="120">
          <template #default="{ row }">¥{{ row.price.toFixed(2) }}</template>
        </el-table-column>
        <el-table-column label="成本" width="120">
          <template #default="{ row }">¥{{ row.cost.toFixed(2) }}</template>
        </el-table-column>
        <el-table-column label="库存" width="100">
          <template #default="{ row }">{{ row.totalStock }}</template>
        </el-table-column>
        <el-table-column label="操作" width="120">
          <template #default="{ row }">
            <el-button size="small" @click="editSku(row)">编辑</el-button>
            <el-button size="small" type="danger" @click="deleteSku(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
      
      <el-button type="primary" style="margin-top: 16px" @click="showAddSkuForm = true">
        <el-icon><Plus /></el-icon> 添加 SKU
      </el-button>
    </el-dialog>

    <!-- 新增/编辑产品对话框 -->
    <el-dialog
      v-model="showProductDialog"
      :title="editingProduct ? '编辑产品' : '新增产品'"
      width="500px"
      @close="resetProductForm"
    >
      <el-form ref="productFormRef" :model="productForm" :rules="productRules" label-width="100px">
        <el-form-item label="产品编码" prop="code">
          <el-input v-model="productForm.code" placeholder="请输入产品编码" :disabled="!!editingProduct" />
        </el-form-item>
        <el-form-item label="产品名称" prop="name">
          <el-input v-model="productForm.name" placeholder="请输入产品名称" />
        </el-form-item>
        <el-form-item label="单位" prop="unitId">
          <el-select v-model="productForm.unitId" placeholder="请选择单位" style="width: 100%">
            <el-option v-for="unit in units" :key="unit.id" :label="`${unit.name} (${unit.symbol})`" :value="unit.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="productForm.description" type="textarea" placeholder="请输入产品描述" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showProductDialog = false">取消</el-button>
        <el-button type="primary" @click="submitProduct" :loading="submitting">确定</el-button>
      </template>
    </el-dialog>

    <!-- 添加/编辑 SKU 对话框 -->
    <el-dialog
      v-model="showSkuDialog"
      :title="editingSku ? '编辑 SKU' : '添加 SKU'"
      width="450px"
      @close="resetSkuForm"
    >
      <el-form ref="skuFormRef" :model="skuForm" :rules="skuRules" label-width="100px">
        <el-form-item label="SKU 编码" prop="skuCode">
          <el-input v-model="skuForm.skuCode" placeholder="请输入 SKU 编码" :disabled="!!editingSku" />
        </el-form-item>
        <el-form-item label="规格" prop="specification">
          <el-input v-model="skuForm.specification" placeholder="如：50kg/袋" />
        </el-form-item>
        <el-form-item label="售价" prop="price">
          <el-input-number v-model="skuForm.price" :min="0" :precision="2" :step="0.1" style="width: 100%" />
        </el-form-item>
        <el-form-item label="成本" prop="cost">
          <el-input-number v-model="skuForm.cost" :min="0" :precision="2" :step="0.1" style="width: 100%" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showSkuDialog = false">取消</el-button>
        <el-button type="primary" @click="submitSku" :loading="submitting">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Search } from '@element-plus/icons-vue'
import { productApi, type Product, type CreateProductDto, type UpdateProductDto, type CreateProductSkuDto, type UpdateProductSkuDto, type Unit } from '@/api/product'

const loading = ref(false)
const submitting = ref(false)
const products = ref<Product[]>([])
const units = ref<Unit[]>([])
const searchKeyword = ref('')
const showProductDialog = ref(false)
const showDetailDialog = ref(false)
const showSkuDialog = ref(false)
const showAddSkuForm = ref(false)
const editingProduct = ref<Product | null>(null)
const editingSku = ref<any>(null)
const currentProduct = ref<Product | null>(null)

const productForm = reactive<CreateProductDto>({
  name: '',
  code: '',
  description: '',
  unitId: 0,
  skus: []
})

const productRules = {
  name: [{ required: true, message: '请输入产品名称', trigger: 'blur' }],
  code: [{ required: true, message: '请输入产品编码', trigger: 'blur' }],
  unitId: [{ required: true, message: '请选择单位', trigger: 'change' }]
}

const skuForm = reactive<CreateProductSkuDto>({
  skuCode: '',
  specification: '',
  price: 0,
  cost: 0
})

const skuRules = {
  skuCode: [{ required: true, message: '请输入 SKU 编码', trigger: 'blur' }],
  specification: [{ required: true, message: '请输入规格', trigger: 'blur' }],
  price: [{ required: true, message: '请输入售价', trigger: 'blur' }],
  cost: [{ required: true, message: '请输入成本', trigger: 'blur' }]
}

const productFormRef = ref()
const skuFormRef = ref()

const loadProducts = async () => {
  loading.value = true
  try {
    const params: any = {}
    if (searchKeyword.value) params.searchKeyword = searchKeyword.value
    const res = await productApi.getProducts(params)
    products.value = res.data
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载失败')
  } finally {
    loading.value = false
  }
}

const loadUnits = async () => {
  try {
    const res = await productApi.getUnits()
    units.value = res.data
  } catch (error: any) {
    ElMessage.error(error.response?.data?.message || '加载单位失败')
  }
}

const resetProductForm = () => {
  editingProduct.value = null
  productForm.name = ''
  productForm.code = ''
  productForm.description = ''
  productForm.unitId = 0
  productForm.skus = []
  productFormRef.value?.clearValidate()
}

const resetSkuForm = () => {
  editingSku.value = null
  skuForm.skuCode = ''
  skuForm.specification = ''
  skuForm.price = 0
  skuForm.cost = 0
  showAddSkuForm.value = false
  skuFormRef.value?.clearValidate()
}

const viewProduct = async (product: Product) => {
  currentProduct.value = product
  showDetailDialog.value = true
}

const editProduct = (product: Product) => {
  editingProduct.value = product
  productForm.name = product.name
  productForm.code = product.code
  productForm.description = product.description || ''
  productForm.unitId = product.unitId
  showProductDialog.value = true
}

const submitProduct = async () => {
  if (!productFormRef.value) return
  
  await productFormRef.value.validate(async (valid: boolean) => {
    if (!valid) return
    
    submitting.value = true
    try {
      if (editingProduct.value) {
        const data: UpdateProductDto = {
          name: productForm.name,
          description: productForm.description || undefined,
          unitId: productForm.unitId || undefined
        }
        await productApi.updateProduct(editingProduct.value.id, data)
        ElMessage.success('更新成功')
      } else {
        // 简化：只创建产品，SKU 在详情中单独添加
        await productApi.createProduct(productForm as CreateProductDto)
        ElMessage.success('创建成功')
      }
      
      showProductDialog.value = false
      resetProductForm()
      loadProducts()
    } catch (error: any) {
      ElMessage.error(error.response?.data?.message || '操作失败')
    } finally {
      submitting.value = false
    }
  })
}

const deleteProduct = async (product: Product) => {
  try {
    await ElMessageBox.confirm(`确定要删除产品"${product.name}"吗？`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    await productApi.deleteProduct(product.id)
    ElMessage.success('删除成功')
    loadProducts()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error.response?.data?.message || '删除失败')
    }
  }
}

const editSku = (sku: any) => {
  editingSku.value = sku
  skuForm.skuCode = sku.skuCode
  skuForm.specification = sku.specification
  skuForm.price = sku.price
  skuForm.cost = sku.cost
  showSkuDialog.value = true
}

const submitSku = async () => {
  if (!skuFormRef.value || !currentProduct.value) return
  
  await skuFormRef.value.validate(async (valid: boolean) => {
    if (!valid) return
    
    submitting.value = true
    try {
      if (editingSku.value) {
        const data: UpdateProductSkuDto = {
          specification: skuForm.specification,
          price: skuForm.price,
          cost: skuForm.cost
        }
        await productApi.updateProductSku(editingSku.value.id, data)
        ElMessage.success('更新成功')
      } else {
        await productApi.createProductSku(currentProduct.value.id, skuForm as CreateProductSkuDto)
        ElMessage.success('添加成功')
      }
      
      showSkuDialog.value = false
      resetSkuForm()
      // 刷新产品详情
      const res = await productApi.getProduct(currentProduct.value.id)
      currentProduct.value = res.data
    } catch (error: any) {
      ElMessage.error(error.response?.data?.message || '操作失败')
    } finally {
      submitting.value = false
    }
  })
}

const deleteSku = async (sku: any) => {
  try {
    await ElMessageBox.confirm(`确定要删除 SKU"${sku.skuCode}"吗？`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    await productApi.deleteProductSku(sku.id)
    ElMessage.success('删除成功')
    // 刷新产品详情
    if (currentProduct.value) {
      const res = await productApi.getProduct(currentProduct.value.id)
      currentProduct.value = res.data
    }
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error.response?.data?.message || '删除失败')
    }
  }
}

onMounted(() => {
  loadProducts()
  loadUnits()
})
</script>

<style scoped>
.products-page {
  padding: 20px;
}

.toolbar {
  display: flex;
  align-items: center;
}
</style>
