# 业务员 App (UniApp-X)

## 项目说明

这是肥料销售系统的业务员移动端应用，使用 UniApp-X 框架开发。

## 功能规划

### 1. 订单管理
- 查看我的订单
- 创建新订单
- 订单状态跟踪

### 2. 客户管理
- 客户列表
- 客户详情（含欠款信息）
- 新增客户

### 3. 产品查询
- 产品目录
- SKU 详情
- 库存查询

### 4. 收款登记
- 记录客户付款
- 拍照上传凭证

## 技术栈

- **框架**: UniApp-X
- **语言**: TypeScript
- **UI**: Uni-ui
- **构建工具**: HBuilderX / Vite

## 项目结构（待创建）

```
SalesApp/
├── pages/
│   ├── index/          # 首页
│   ├── orders/         # 订单列表
│   ├── order-detail/   # 订单详情
│   ├── create-order/   # 创建订单
│   ├── customers/      # 客户列表
│   ├── products/       # 产品列表
│   └── payment/        # 收款登记
├── components/         # 公共组件
├── api/               # API 接口
├── store/             # 状态管理
├── utils/             # 工具函数
└── static/            # 静态资源
```

## 开发准备

1. 安装 HBuilderX
2. 安装 UniApp-X 插件
3. 克隆项目后导入 HBuilderX

## API 配置

在 `manifest.json` 中配置后端 API 地址：

```json
{
  "uni-app-x": {
    "networkTimeout": {
      "request": 30000
    }
  }
}
```

## 运行平台

- Android
- iOS
- 鸿蒙（HarmonyOS）

## 后续开发

本项目将在后续迭代中完成开发。
