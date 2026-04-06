# 肥料销售系统

一个基于 .NET 9 + EF Core + PostgreSQL 的肥料销售管理系统，包含后台管理端（Vue3 + Element Plus）和业务员 App（UniApp-X）。

## 系统架构

### 后端技术栈
- **.NET 9** - 最新版本的.NET框架
- **Entity Framework Core 9** - ORM框架
- **PostgreSQL** - 关系型数据库
- **ASP.NET Core Web API** - RESTful API

### 前端技术栈
- **管理端**: Vue 3 + TypeScript + Element Plus + Vite
- **业务员App**: UniApp-X (待实现)

## 核心功能

### 1. 多SKU+批次体系
- 产品支持多个SKU（规格型号）
- 每个SKU支持多个生产批次
- 批次管理包含：批号、生产日期、有效期、库存数量、仓库位置
- 先进先出（FIFO）库存管理

### 2. 订单管理
- 创建销售订单
- 订单确认
- 订单发货（关联批次扣减库存）
- 订单状态跟踪（Pending → Confirmed → Delivered → Completed）

### 3. 赊销支持
- 客户信用额度管理
- 订单支持赊销标记
- 赊销到期日设置
- 客户欠款实时统计

### 4. 支付管理
- 支持多种支付方式（现金、银行转账、微信、支付宝）
- **一笔支付可分配至多个订单**
- 支付记录追溯
- 自动更新订单支付状态

## 项目结构

```
FertilizerSalesSystem/
├── src/
│   ├── Backend/
│   │   └── FertilizerSales.API/
│   │       ├── Controllers/      # API控制器
│   │       ├── Data/             # DbContext
│   │       ├── Dtos/             # 数据传输对象
│   │       ├── Models/           # 实体模型
│   │       ├── Services/         # 业务服务
│   │       └── Program.cs        # 入口文件
│   └── Frontend/
│       ├── Admin/                # Vue3管理端
│       │   └── src/
│       │       ├── api/          # API调用
│       │       ├── router/       # 路由配置
│       │       ├── stores/       # Pinia状态管理
│       │       ├── utils/        # 工具函数
│       │       └── views/        # 页面组件
│       └── SalesApp/             # UniApp-X业务员端（待实现）
```

## 快速开始

### 环境要求
- .NET 9 SDK
- Node.js 18+
- PostgreSQL 15+

### 数据库配置

1. 创建PostgreSQL数据库：
```sql
CREATE DATABASE fertilizer_sales;
```

2. 修改连接字符串（`appsettings.json`）：
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=fertilizer_sales;Username=postgres;Password=your_password"
  }
}
```

### 启动后端

```bash
cd src/Backend/FertilizerSales.API
dotnet restore
dotnet run
```

访问 Swagger: http://localhost:5000/swagger

### 启动管理端

```bash
cd src/Frontend/Admin
npm install
npm run dev
```

访问: http://localhost:3000

## API接口

### 订单相关
- `GET /api/orders` - 获取订单列表
- `GET /api/orders/{id}` - 获取订单详情
- `POST /api/orders` - 创建订单
- `POST /api/orders/{id}/confirm` - 确认订单
- `POST /api/orders/{id}/deliver` - 发货（需传入批次ID列表）

### 支付相关
- `GET /api/payments` - 获取支付列表
- `GET /api/payments/{id}` - 获取支付详情
- `POST /api/payments` - 创建支付
- `POST /api/payments/{id}/allocate` - 分配支付到多个订单

## 数据模型

### 核心实体
- **Product** - 产品
- **ProductSku** - 产品SKU
- **InventoryBatch** - 库存批次
- **Customer** - 客户（含信用额度）
- **Order** - 订单
- **OrderItem** - 订单项
- **Payment** - 收款
- **OrderPayment** - 订单 - 支付关联（支持一对多）

## 业务特色

1. **批次追溯**: 每笔出库都记录对应的批次，支持产品质量追溯
2. **灵活支付**: 客户可以一次支付多笔订单款项，系统自动分配
3. **赊销风控**: 实时监控客户欠款，支持信用额度控制
4. **库存管理**: 基于批次的精细库存管理，支持先进先出

## 后续开发计划

- [ ] 完整的客户管理模块
- [ ] 完整的产品管理模块
- [ ] 库存入库功能
- [ ] 业务员App（UniApp-X）
- [ ] 用户认证与授权
- [ ] 数据报表与统计
- [ ] 移动端适配优化

## License

MIT
