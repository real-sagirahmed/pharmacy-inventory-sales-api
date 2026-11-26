# **Project-03: Pharmacy Inventory & Sales API — Complete Documentation**

এই Project-এর মাধ্যমে আমরা একটি বাস্তব Pharmacy Management System-এর Backend REST API তৈরি করব।

এটি আগের দুটি Project-এর তুলনায় বেশি গুরুত্বপূর্ণ Business Logic এবং Database Engineering ধারণা শেখাবে।

* **Project-01:** Blog Management REST API — CRUD, EF Core, SQL Server, Layered Architecture।  
* **Project-02:** Task Management REST API — Authentication, JWT, RBAC, User-specific Data Access।  
* **Project-03:** Pharmacy Inventory & Sales API — Inventory, Purchase, Stock, Batch, Expiry, Sales, Financial Calculation এবং Database Transactions।

এখানে লক্ষ্য শুধু API Endpoint তৈরি করা নয়। বরং একটি Pharmacy কীভাবে Medicine ক্রয় করে, Stock সংরক্ষণ করে, Batch ও Expiry Track করে এবং Customer-এর কাছে বিক্রি করে—সেই সম্পূর্ণ Business Workflow Backend-এ বাস্তবায়ন করা।

# **Pharmacy Inventory & Sales API**

Business-oriented Pharmacy Management Backend

Inventory Management  
Sales & Transactions  
ASP.NET Core 9

| Component | Technology |
| ----- | ----- |
| Framework | ASP.NET Core 9 Web API |
| Language | C\# |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 9 |
| Authentication | ASP.NET Core Identity |
| Authorization | JWT \+ RBAC |
| API Documentation | Swagger / OpenAPI |
| Testing | xUnit \+ Postman |
| Version Control | Git & GitHub |
| IDE | Visual Studio Code |

## **1\. Project Overview**

Pharmacy Inventory & Sales API হলো এমন একটি Backend Application, যার মাধ্যমে একটি Pharmacy-এর দৈনন্দিন ব্যবসায়িক কার্যক্রম পরিচালনা করা যাবে।

একটি Pharmacy-তে সাধারণত নিচের কাজগুলো হয়:

1. Medicine তৈরি ও সংরক্ষণ।  
2. Medicine Supplier পরিচালনা।  
3. Supplier থেকে Medicine Purchase।  
4. Purchase অনুযায়ী Stock বৃদ্ধি।  
5. Medicine-এর Batch ও Expiry Date Track।  
6. Customer-এর কাছে Medicine Sale।  
7. Sale অনুযায়ী Stock হ্রাস।  
8. Expired Medicine শনাক্ত।  
9. Purchase ও Sales Reports তৈরি।  
10. Profit/Loss এবং Inventory Valuation হিসাব।

আমাদের API এই কাজগুলোকে একটি সমন্বিত Backend System-এ পরিচালনা করবে।

## **2\. Project Objectives**

এই Project সম্পন্ন করার পর নিচের Engineering Skills অর্জন করবেন:

| No. | Learning Objective |
| ----- | ----- |
| 01 | Complex Entity Relationship Design |
| 02 | EF Core One-to-Many Relationships |
| 03 | EF Core Many-to-Many Relationships |
| 04 | Medicine & Supplier Management |
| 05 | Purchase Management |
| 06 | Stock Inward Management |
| 07 | Batch-wise Inventory |
| 08 | Expiry Tracking |
| 09 | FIFO Stock Allocation |
| 10 | Sales Processing |
| 11 | Inventory Transaction Management |
| 12 | Database Transaction & Rollback |
| 13 | Concurrency Control |
| 14 | Financial Calculation |
| 15 | Sales & Purchase Reports |
| 16 | SQL Query Optimization |
| 17 | Secure API Development |
| 18 | Automated Testing |

## **3\. Project Scope & Business Modules**

আমরা Project-টিকে ৮টি প্রধান Module-এ ভাগ করব।

## **Core Business Modules**

[Prescription Refills \- Your Local Sandy Pharmacy](https://images.openai.com/static-rsc-4/zfYLjjl6OQYbJE76tEAbGv5bDEwNNYmt2AaWrdrmcE-1Q73DRbZm3Cy_hSysdXFIk2VBO0xz47VQV9KZpoiHrtpu61HdwXwC-rM8CR2F26xiYS_ozehnxPk5OD2kiryaQ-JULoZym15ZI73hknJyN4CUi2LOqdLSMVpeQzUK2dE?purpose=inline)

**01\. Medicine Management**

Medicine Catalog, Category, Unit, Pricing

[Our Services \- MacariusHealth](https://images.openai.com/static-rsc-4/74nHAj_XA231jWdYyDEkePe6BzZHWFZ2eu4mAzL_k6vzSdcApQLzGQrnkta_e84Mqtwm3-k9X4FjMR8vuoF4s91Dct8qm550b-CO8O41vi5Cm5Bx4jY3O7VWngkzoy2DUzEo4thsv6vZMZciu6EmTHyMSxQTwlszgyip532EvzU?purpose=inline)

**02\. Supplier & Purchase**

Supplier, Purchase Order, GRN

[Vamida kommt zu Aponow \| APOTHEKE ADHOC](https://images.openai.com/static-rsc-4/IL7Rbbj36MH6VgFeILIPlxPy79JqnW7RPi6YTlhiaSELgft_TAsXUBGmIpfoLXo5tJLP9L_XYhWcPIdnhxL4jJpXxEEfMp7WP58nnhFeEeqgdbPcsNMmObSXi_zVWUgB-JkhBewKermn2jJ3gDjNxiNPBcD2MoEET1_LJWIeh64?purpose=inline)

**03\. Stock Management**

Stock In, Stock Out, Adjustments

[Systech unveils rework and manual aggregation solutions for pharma packs \| Packaging Europe](https://images.openai.com/static-rsc-4/GpcaYvRBpVQL3q3UtyXR-JqFGYGEVZszWF0oSfW2Jv406SBjQm9q_xYvvSt4pP30zjdC9u9v2qqDfNI1tmDbhwtoIALBVRdd03CgPnGppbdQqeBrhcJ0MFUCzXpQuYqyE2VkA0HC4zYNbiOphQHDdRikbjpaHfb5puW8TiSlB3M?purpose=inline)

**04\. Batch & Expiry**

Batch Tracking, FIFO, Expiry Alerts

[Pharmacy Billing Problems? How Modern Software Fixes Errors & Delays](https://images.openai.com/static-rsc-4/yJGxVXpAQKvR9gzRYq8gCpq6M4M3YBOz8n_UkZnKXq-GoUjqUdgj7_mF3oTPevs_7mJF-B5-R5KQHgyziUqfys6O4BRuzhtvOpVOUIjQryHKtwov9r82J0zF7R_wByD-N3WWtWMYXOyR5lHufWOI8UD7V-YGdy5DxajbbqUcGtg?purpose=inline)

**05\. Sales Processing**

POS, Invoice, Discounts, Payments

[Pharma Sales Power BI Dashboard](https://images.openai.com/static-rsc-4/xlxThtCdnd1VNueuy8y3zTMj_t9dzTDFCtVQb8XaD4YLZnIvBGnZHoBa-TA_lbvViTKd5_JpV15aWigs1aJrg2SVDKrSJM3FkakaNVj2AYvTKYi_ZNOy-scnfsn1ro0Sqa7j6rJdkdW26mayUv-91HVDc2J4pUWxs13BbgZI4O0?purpose=inline)

**06\. Reports**

Sales, Purchase, Profit/Loss

[Como Fazer Controle de Estoque em Farmácias](https://images.openai.com/static-rsc-4/Lp-HAd6Ld2N2B2Jz7LEYcoy9I1fTwQnEu51V48MRHjr4Fuof8glEsNha8_9kE8NnOkYFWd3dXo1xwLcJgp8sMiCvS5ALGjw9PYqbad9z9j86_eKGogfUQ6GHrrJXLhgwFsHpRpWM3bYhriJzEPj7bv9nUAUkzIMKCaiM5wozLDI?purpose=inline)

**07\. User & Security**

Admin, Manager, Cashier, RBAC

[Pharmacist taking inventory of the medicines at the drugstore](https://images.openai.com/static-rsc-4/vplf44Lpnvs1fh804Loxjl79yRjUyKivzhl0dVlRGmIuQZo3HtHR-0q7v3l-lFtr4T2J0RR7O5J0LH0RbNTEKOCwqVc0WhOJ88Xbb2tU-Yjq2HsXsYxNwlGYdKcWGlw3N4E-ccSuBAlO-lR95YMn57M0Mf21wObxiG8w396SYwY74R2H2b2jF3ST35ssFWLr?purpose=inline)

**08\. Audit & System**

Audit Logs, Stock History, Settings

### **3.1 Medicine Management**

Medicine-এর Master Data পরিচালনা করা।

Features:

* Add Medicine  
* Update Medicine  
* Get All Medicines  
* Get Medicine by ID  
* Delete/Deactivate Medicine  
* Medicine Search  
* Category Management  
* Generic Name Management  
* Manufacturer Management  
* Unit Management  
* Purchase Price  
* Selling Price  
* Minimum Stock Level

### **3.2 Supplier & Purchase Management**

Supplier থেকে Medicine কেনার প্রক্রিয়া পরিচালনা করা।

Features:

* Supplier Registration  
* Supplier Update  
* Supplier List  
* Create Purchase  
* Purchase Details  
* Purchase Item Management  
* Goods Received Note (GRN)  
* Purchase Invoice Number  
* Purchase Payment  
* Purchase History

### **3.3 Stock Management**

Medicine-এর Stock পরিচালনা করা।

Features:

* Stock In  
* Stock Out  
* Stock Adjustment  
* Stock Transfer (Future Enhancement)  
* Current Stock  
* Low Stock Alert  
* Stock Ledger  
* Stock Movement History

### **3.4 Batch & Expiry Tracking**

প্রতিটি Medicine-এর Batch আলাদাভাবে Track করা।

Features:

* Batch Number  
* Manufacturing Date  
* Expiry Date  
* Batch Quantity  
* Available Quantity  
* Batch Purchase Price  
* Batch Selling Price  
* Expiry Alert  
* Expired Stock Report  
* Near Expiry Report

### **3.5 Sales Processing**

Customer-এর কাছে Medicine বিক্রির প্রক্রিয়া পরিচালনা করা।

Features:

* Create Sale  
* Add Multiple Medicines  
* Quantity Calculation  
* Discount Calculation  
* Tax Calculation (Configurable)  
* FIFO Stock Allocation  
* Invoice Generation  
* Payment Recording  
* Sales History  
* Sale Details

### **3.6 Reports API**

Business Analytics এবং Reports তৈরি করা।

Features:

* Daily Sales Report  
* Monthly Sales Report  
* Purchase Report  
* Stock Report  
* Low Stock Report  
* Expiry Report  
* Profit/Loss Report  
* Sales Summary  
* Top Selling Medicines  
* Inventory Valuation

### **3.7 User & Security**

| Role | Responsibility |
| ----- | ----- |
| Admin | Full System Management |
| Manager | Purchase, Inventory, Reports |
| Cashier | Sales & Customer Transactions |

### **3.8 Audit & System Management**

* User Activity Logs  
* Stock Movement Logs  
* Purchase Audit  
* Sales Audit  
* CreatedBy / UpdatedBy  
* System Settings

## **4\. System Architecture**

আমরা Layered Architecture ব্যবহার করব। Project বড় হলেও অপ্রয়োজনীয় Over-engineering করব না।

**Client Layer**

Angular / React / Postman

**API Layer**

Controllers · DTOs · Validation

**Business Logic Layer**

Medicine · Purchase · Inventory · Sales · Reports

**Data Access Layer**

EF Core · DbContext · Transactions

**SQL Server**

Medicines · Purchases · Batches · Sales · Stock Ledger

### **Layer Responsibilities**

| Layer | Responsibility |
| ----- | ----- |
| Controllers | HTTP Request & Response |
| DTOs | Data Transfer |
| Services | Business Rules |
| Models | Database Entities |
| Data | EF Core DbContext |
| Middleware | Global Error Handling |
| Identity | Authentication |
| JWT | Token Validation |
| Transactions | Atomic Business Operations |

**গুরুত্বপূর্ণ Design Decision:** Purchase এবং Sale-এর মতো Critical Operation Service Layer-এ Transaction-এর মাধ্যমে পরিচালনা করব। Controller-এ Business Logic লিখব না।

## **5\. Database Design & Entity Relationship**

এই Project-এর সবচেয়ে গুরুত্বপূর্ণ অংশ হলো Database Design।

কারণ Pharmacy System-এ একটি Medicine-এর একাধিক Batch থাকতে পারে, একটি Purchase-এ একাধিক Medicine থাকতে পারে এবং একটি Sale-এ একাধিক Medicine বিক্রি হতে পারে।

Database Name:

```
PharmacyManagementDb
```

### **5.1 Database Tables**

আমরা নিচের Tables তৈরি করব।

| No. | Table | Purpose |
| ----- | ----- | ----- |
| 01 | Medicines | Medicine Information |
| 02 | Categories | Medicine Categories |
| 03 | GenericNames | Generic Information |
| 04 | Manufacturers | Manufacturer Information |
| 05 | Units | Medicine Units |
| 06 | Suppliers | Supplier Information |
| 07 | Purchases | Purchase Header |
| 08 | PurchaseItems | Purchase Details |
| 09 | Batches | Batch & Stock |
| 10 | Sales | Sales Header |
| 11 | SaleItems | Sales Details |
| 12 | SaleItemBatchAllocations | FIFO Batch Allocation |
| 13 | Payments | Payment Transactions |
| 14 | StockTransactions | Stock Movement Ledger |
| 15 | Customers | Customer Information |
| 16 | AuditLogs | User Activity Logs |
| 17 | AspNetUsers | User Accounts |
| 18 | AspNetRoles | User Roles |
| 19 | AspNetUserRoles | User-Role Relationship |

Identity Tables-এর বাকি Standard Tables EF Core Identity Migration তৈরি করবে।

### **5.2 Medicines Entity**

Medicine-এর মূল Information সংরক্ষণ করবে।

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| Name | nvarchar(200) | Medicine Name |
| GenericNameId | int | Foreign Key |
| CategoryId | int | Foreign Key |
| ManufacturerId | int | Foreign Key |
| UnitId | int | Foreign Key |
| SKU | nvarchar(50) | Unique Code |
| Barcode | nvarchar(100) | Barcode |
| ReorderLevel | int | Minimum Stock |
| IsActive | bit | Active Status |
| CreatedAt | datetime2 | Created Date |

**Design Decision:** Purchase Price ও Selling Price-কে Medicine-এর Master Record-এ স্থায়ী Stock Value হিসেবে ধরব না। প্রতিটি Batch-এ Purchase Cost ও Selling Price সংরক্ষণ করব। কারণ একই Medicine বিভিন্ন Purchase-এ ভিন্ন দামে কেনা হতে পারে।

### **5.3 Suppliers Entity**

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| Name | nvarchar(200) | Supplier Name |
| ContactPerson | nvarchar(150) | Contact Person |
| Phone | nvarchar(20) | Phone |
| Email | nvarchar(150) | Email |
| Address | nvarchar(500) | Address |
| IsActive | bit | Status |
| CreatedAt | datetime2 | Created Date |

### **5.4 Purchases Entity**

Purchase-এর Header Information থাকবে।

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| InvoiceNumber | nvarchar(50) | Internal Invoice |
| SupplierId | int | Foreign Key |
| SupplierInvoiceNumber | nvarchar(100) | Supplier Invoice |
| PurchaseDate | datetime2 | Purchase Date |
| SubTotal | decimal(18,2) | Total Amount |
| DiscountAmount | decimal(18,2) | Discount |
| TaxAmount | decimal(18,2) | Tax |
| GrandTotal | decimal(18,2) | Final Amount |
| PaidAmount | decimal(18,2) | Paid |
| Status | int | Purchase Status |
| CreatedBy | nvarchar(450) | User ID |

### **5.5 PurchaseItems Entity**

একটি Purchase-এর প্রতিটি Medicine আলাদা Row হিসেবে থাকবে।

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| PurchaseId | int | Foreign Key |
| MedicineId | int | Foreign Key |
| BatchNumber | nvarchar(100) | Batch |
| Quantity | int | Purchased Quantity |
| FreeQuantity | int | Bonus Quantity |
| UnitCost | decimal(18,2) | Purchase Cost |
| SellingPrice | decimal(18,2) | Selling Price |
| ManufacturingDate | date | MFG |
| ExpiryDate | date | EXP |

### **5.6 Batches Entity**

এটি আমাদের Inventory System-এর মূল Table।

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| MedicineId | int | Foreign Key |
| PurchaseItemId | int | Foreign Key |
| BatchNumber | nvarchar(100) | Batch Number |
| ManufacturingDate | date | MFG Date |
| ExpiryDate | date | EXP Date |
| PurchasePrice | decimal(18,2) | Cost Per Unit |
| SellingPrice | decimal(18,2) | Selling Price |
| InitialQuantity | int | Received Quantity |
| AvailableQuantity | int | Current Quantity |
| CreatedAt | datetime2 | Created Date |

**Important:** `AvailableQuantity` বর্তমান Stock দ্রুত Query করার জন্য রাখা হবে। কিন্তু Stock-এর প্রকৃত Movement `StockTransactions`\-এ Ledger হিসেবে সংরক্ষিত হবে। দুইটির মধ্যে Consistency বজায় রাখতে একই Database Transaction ব্যবহার করব।

### **5.7 Sales Entity**

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| InvoiceNumber | nvarchar(50) | Invoice |
| CustomerId | int | Foreign Key, Nullable |
| SaleDate | datetime2 | Sale Date |
| SubTotal | decimal(18,2) | Subtotal |
| DiscountAmount | decimal(18,2) | Discount |
| TaxAmount | decimal(18,2) | Tax |
| GrandTotal | decimal(18,2) | Final Amount |
| PaidAmount | decimal(18,2) | Paid |
| DueAmount | decimal(18,2) | Outstanding |
| Status | int | Sale Status |
| CreatedBy | nvarchar(450) | User ID |

### **5.8 SaleItems Entity**

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| SaleId | int | Foreign Key |
| MedicineId | int | Foreign Key |
| Quantity | int | Sold Quantity |
| UnitPrice | decimal(18,2) | Selling Price |
| UnitCost | decimal(18,2) | Cost Snapshot |
| DiscountAmount | decimal(18,2) | Discount |
| LineTotal | decimal(18,2) | Final Line Amount |

`UnitCost` stores the Cost at the time of Sale. Even if the Cost changes in a subsequent Purchase, the Profit Calculation of previous Sales will remain unchanged.

### **5.9 SaleItemBatchAllocations Entity**

According to FIFO, a single Sale Item can take stock from multiple Batches.

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| SaleItemId | int | Foreign Key |
| BatchId | int | Foreign Key |
| Quantity | int | Allocated Quantity |
| UnitCost | decimal(18,2) | Batch Cost Snapshot |

Example:

A Medicine requires 15 Units.

| Batch | Available | Allocated |
| ----- | ----- | ----- |
| BATCH-A | 10 | 10 |
| BATCH-B | 20 | 5 |

Total Sold \= 15 Units.

### **5.10 StockTransactions Entity**

Every Stock Movement will have a Historical Record.

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | long | Primary Key |
| MedicineId | int | Foreign Key |
| BatchId | int | Foreign Key |
| TransactionType | int | Movement Type |
| QuantityIn | int | Stock In |
| QuantityOut | int | Stock Out |
| BalanceAfter | int | Batch Balance |
| ReferenceType | nvarchar(50) | Purchase/Sale/Adjustment |
| ReferenceId | int | Source ID |
| CreatedAt | datetime2 | Transaction Date |
| CreatedBy | nvarchar(450) | User ID |

Stock Transaction Historical Records generally cannot be edited or deleted. In case of an error, a new Reversal or Adjustment Transaction will be created.

### **5.11 Entity Relationship Diagram**

**Master Data**

**Categories**

1 → N Medicines

**GenericNames**

1 → N Medicines

**Manufacturers**

1 → N Medicines

**Units**

1 → N Medicines

**Medicines**

PK: Id · SKU · Name

**PurchaseItems**

Purchase Details

**Batches**

Medicine Stock

**StockTransactions**

Stock In / Stock Out / Adjustments

**Purchase Workflow**

**Suppliers**

**Purchases**

**PurchaseItems**

**Sales Workflow**

**Sales**

**SaleItems**

**BatchAllocations**

**Relationship Summary:**

| Relationship | Type |
| ----- | ----- |
| Category → Medicines | One-to-Many |
| GenericName → Medicines | One-to-Many |
| Manufacturer → Medicines | One-to-Many |
| Supplier → Purchases | One-to-Many |
| Purchase → PurchaseItems | One-to-Many |
| Medicine → Batches | One-to-Many |
| Sale → SaleItems | One-to-Many |
| SaleItem → BatchAllocations | One-to-Many |
| Batch → BatchAllocations | One-to-Many |
| Medicine → StockTransactions | One-to-Many |

## **6\. Core Business Workflow**

Now let's see how a Pharmacy operates in practice.

### **6.1 Purchase Workflow**

1. **Supplier Selection**  
   Select an existing Supplier or create a new Supplier.  
2. **Create Purchase**  
   Provide Supplier Invoice and Purchase Date.  
3. **Medicine Selection**  
   Add multiple Medicines and Quantities.  
4. **Provide Batch Information**  
   Batch Number, MFG, EXP, Purchase Cost, and Selling Price.  
5. **Purchase Calculation**  
   Subtotal, Discount, Tax, and Grand Total calculation.  
6. **Goods Received**  
   Verify received Quantity and Receive Purchase.  
7. **Stock In**  
   Create Batch and increase AvailableQuantity.  
8. **Stock Ledger**  
   Create Purchase Stock In Record in StockTransactions.

Purchase Completed

Creating a Purchase Draft will not increase stock. Stock will only increase after successful Purchase Receive.

### **6.2 Sales Workflow**

1. **Medicine Selection**  
   Cashier searches for Medicine.  
2. **Provide Quantity**  
   Determine how many Units the customer will buy.  
3. **Stock Availability Check**  
   Verify whether sufficient sellable stock is available.  
4. **FIFO Batch Allocation**  
   Allocate stock from eligible Batches that expire sooner.  
5. **Sales Calculation**  
   Calculate Unit Price, Quantity, Discount, and Tax.  
6. **Payment Recording**  
   Calculate Paid Amount and Due Amount.  
7. **Stock Deduction**  
   Deduct AvailableQuantity from Batch.  
8. **Sales Invoice**  
   Save Sale, SaleItems, and Batch Allocations.  
9. **Stock Ledger**  
   Create Stock Out Record for each Batch.

Sale Completed

### **6.3 Key Differences Between Purchase and Sale**

| Operation | Stock Effect |
| ----- | ----- |
| Create Purchase Draft | No Change |
| Receive Purchase | Stock Increase |
| Create Sale | Stock Decrease |
| Cancel Draft Sale | No Change |
| Return Completed Sale | Stock Increase, if eligible and approved |
| Stock Adjustment | Increase or Decrease |

## **7\. FIFO Inventory Management**

One of the most critical business logics of this project is FIFO.

FIFO \= First In, First Out.

In other words, stock that arrives first is sold first. However, for a Pharmacy, prioritizing Expiry Management is essential, so we will use a **FEFO (First Expired, First Out)** Allocation Strategy.

This means an eligible Batch with an earlier Expiry Date will be sold first.

### **7.1 Example Scenario**

A Medicine has three Batches.

| Batch | Purchase Date | Expiry Date | Available |
| ----- | ----- | ----- | ----- |
| BATCH-A | 01 Nov 2026 | 30 Jun 2027 | 50 |
| BATCH-B | 10 Nov 2026 | 31 Mar 2027 | 30 |
| BATCH-C | 15 Nov 2026 | 31 Dec 2027 | 40 |

A customer wants to purchase 45 Units.

According to FEFO:

| Batch | Available | Sold | Remaining |
| ----- | ----- | ----- | ----- |
| BATCH-B | 30 | 30 | 0 |
| BATCH-A | 50 | 15 | 35 |
| BATCH-C | 40 | 0 | 40 |

Total Sold: 45 Units

Here, BATCH-B has the earliest Expiry Date, so it is sold first.

### **7.2 FEFO Query Logic**

When selecting an Eligible Batch:

```
SELECT *
FROM Batches
WHERE MedicineId = @MedicineId
  AND AvailableQuantity > 0
  AND ExpiryDate > @BusinessDate
ORDER BY ExpiryDate ASC, Id ASC;
```

This is a Conceptual Query. Production implementation requires Transaction Isolation, Row Locking, and Concurrent Sale Protection.

**Important Business Rules:**

* Expired Batches cannot be sold.  
* If AvailableQuantity is zero, it cannot be sold.  
* If stock exists in other Batches, allocation will occur from eligible Batches.  
* Expiry Date takes priority.  
* If Expiry Dates are identical, Received Date or a designated tie-breaker will be used.  
* If stock is insufficient, the entire Sale is rejected; partial sales are not allowed.

### **7.3 FIFO vs. FEFO**

| FIFO | FEFO |
| ----- | ----- |
| Earlier purchased stock first | Stock expiring sooner first |
| Based on Purchase Date | Based on Expiry Date |
| General Inventory | More suitable for Pharmacy Inventory |

In our project, the FIFO concept will remain for Purchase and Stock History, but Medicine Sale Allocation will use FEFO.

## **8\. Stock Calculation & Financial Logic**

### **8.1 Purchase Calculation**

Suppose:

* Medicine A \= 100 Unit  
* Purchase Price \= ৳10  
* Medicine B \= 50 Unit  
* Purchase Price \= ৳20

Subtotal:

$(100\times 10)+(50\times 20)=2000$

Discount \= ৳100

Tax \= ৳0

$GrandTotal=2000-100+0$  
Grand Total \= ৳1,900

### **8.2 Sales Calculation**

Suppose:

* Quantity \= 10  
* Selling Price \= ৳15  
* Discount \= ৳10  
* Tax \= ৳0

$Subtotal=10\times 15=150$

$GrandTotal=150-10=140$

Customer Paid \= ৳100

$DueAmount=140-100=40$  
Due Amount \= ৳40

### **8.3 Profit Calculation**

Suppose:

* Selling Revenue \= ৳140  
* Cost of Goods Sold \= ৳90

$GrossProfit=Revenue-COGS$

$GrossProfit=140-90=50$  
Gross Profit \= ৳50

Here, the accounting treatment for Discount and Tax must be properly defined. Operating Expenses must be deducted from Gross Profit before it can be termed Net Profit.

### **8.4 Financial Calculation Rules**

| Field | Calculation |
| ----- | ----- |
| SubTotal | Sum of Line Amounts |
| DiscountAmount | Approved Discount |
| TaxAmount | Configured Tax |
| GrandTotal | Subtotal \- Discount \+ Tax |
| PaidAmount | Total Payments |
| DueAmount | GrandTotal \- PaidAmount |
| COGS | Sum of Allocated Quantity × Batch Cost |
| GrossProfit | Net Sales Revenue \- COGS |

**Technical Rules:**

* Use `decimal` for monetary values, not `double`.  
* In the database, use `decimal(18,2)` or defined precision as required.  
* Calculations must take place server-side.  
* Do not trust client-submitted GrandTotal.  
* The server will validate Discount and Tax limits.  
* Total payment cannot exceed GrandTotal unless a specific Refund/Overpayment Policy exists.

## **9\. Database Transaction Management**

This is one of the most critical engineering topics in Project-03.

Suppose a customer wants to buy 10 Medicines.

Completing a single Sale requires multiple operations in the database:

1. Sale Header Insert.  
2. SaleItems Insert.  
3. Batch Allocation Insert.  
4. Batch Stock Deduct.  
5. StockTransactions Insert.  
6. Payment Insert.

If any one of these fails, the entire Sale Operation must Rollback.

### **9.1 Transaction Workflow**

**Begin Transaction**

Validate Stock & Batch  
Insert Sale & Sale Items  
Allocate Batches & Deduct Stock  
Insert Stock Ledger & Payments

**Commit**

All operations successful

**Rollback**

Any operation fails

### **9.2 EF Core Transaction Example**

```
await using var transaction =
    await _context.Database.BeginTransactionAsync(
        cancellationToken
    );

try
{
    // 1. Validate stock
    // 2. Create sale
    // 3. Create sale items
    // 4. Allocate batches
    // 5. Update stock
    // 6. Create stock transactions
    // 7. Create payment

    await _context.SaveChangesAsync(cancellationToken);

    await transaction.CommitAsync(cancellationToken);
}
catch
{
    await transaction.RollbackAsync(cancellationToken);
    throw;
}
```

This is the basic structure of a transaction. A production implementation must include Idempotency, Concurrency, and Validation.

### **9.3 Concurrency Control**

If two cashiers attempt to sell medicine from the same Batch at the exact same time, there is a risk of stock over-selling.

Example:

* Available Stock \= 10  
* Cashier A wants 8  
* Cashier B wants 7

If both read the same stale stock value, a total of 15 Units might be sold.

To prevent this:

* Use Database Transactions.  
* Perform Atomic Conditional Stock Updates.  
* Apply SQL Server Row Locking or an appropriate Isolation Strategy.  
* Verify whether the stock update succeeded.  
* Use `rowversion` for Optimistic Concurrency Control if necessary.

Example:

```
UPDATE Batches
SET AvailableQuantity = AvailableQuantity - @Quantity
WHERE Id = @BatchId
  AND AvailableQuantity >= @Quantity;
```

Then inspect affected rows.

* 1 Row affected \= Stock Deduction succeeded.  
* 0 Rows affected \= Insufficient Stock or Concurrent Update.

Merely using a Transaction does not solve all Concurrency Problems. Proper Isolation and Atomic Updates are required.

## **10\. API Endpoint Specification**

Base URL:

```
https://localhost:7080/api
```

Our API will contain the following Controllers:

* AuthController  
* MedicinesController  
* CategoriesController  
* SuppliersController  
* PurchasesController  
* InventoryController  
* SalesController  
* CustomersController  
* ReportsController  
* AdminController

### **10.1 Authentication API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/auth/register` | Register User |
| POST | `/auth/login` | Login |
| POST | `/auth/refresh` | Refresh Token |
| POST | `/auth/logout` | Logout |
| GET | `/auth/me` | Current User |

### **10.2 Medicine API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/medicines` | Create Medicine |
| GET | `/medicines` | Get All Medicines |
| GET | `/medicines/{id}` | Get Medicine |
| PUT | `/medicines/{id}` | Update Medicine |
| DELETE | `/medicines/{id}` | Deactivate Medicine |
| GET | `/medicines/search` | Search Medicines |
| GET | `/medicines/{id}/stock` | Medicine Stock Details |

### **10.3 Category, Generic & Manufacturer API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/categories` | Create Category |
| GET | `/categories` | Get Categories |
| PUT | `/categories/{id}` | Update Category |
| DELETE | `/categories/{id}` | Deactivate Category |
| POST | `/generic-names` | Create Generic |
| GET | `/generic-names` | Get Generics |
| POST | `/manufacturers` | Create Manufacturer |
| GET | `/manufacturers` | Get Manufacturers |

### **10.4 Supplier API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/suppliers` | Create Supplier |
| GET | `/suppliers` | Get Suppliers |
| GET | `/suppliers/{id}` | Get Supplier |
| PUT | `/suppliers/{id}` | Update Supplier |
| DELETE | `/suppliers/{id}` | Deactivate Supplier |

### **10.5 Purchase API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/purchases` | Create Purchase Draft |
| GET | `/purchases` | Get Purchases |
| GET | `/purchases/{id}` | Purchase Details |
| POST | `/purchases/{id}/receive` | Receive Purchase |
| POST | `/purchases/{id}/cancel` | Cancel Draft Purchase |
| GET | `/purchases/{id}/items` | Purchase Items |

### **10.6 Inventory API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| GET | `/inventory/stock` | Current Stock |
| GET | `/inventory/low-stock` | Low Stock |
| GET | `/inventory/near-expiry` | Near Expiry |
| GET | `/inventory/expired` | Expired Stock |
| GET | `/inventory/batches` | Batch List |
| GET | `/inventory/batches/{id}` | Batch Details |
| POST | `/inventory/adjustments` | Stock Adjustment |
| GET | `/inventory/transactions` | Stock Ledger |

### **10.7 Sales API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/sales` | Create Sale |
| GET | `/sales` | Get Sales |
| GET | `/sales/{id}` | Sale Details |
| GET | `/sales/{id}/invoice` | Invoice Details |
| POST | `/sales/{id}/payments` | Record Payment |
| POST | `/sales/{id}/returns` | Create Sale Return |
| GET | `/sales/{id}/allocations` | Batch Allocation Details |

### **10.8 Customer API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| POST | `/customers` | Create Customer |
| GET | `/customers` | Get Customers |
| GET | `/customers/{id}` | Get Customer |
| PUT | `/customers/{id}` | Update Customer |
| GET | `/customers/{id}/sales` | Customer Sales History |

### **10.9 Reports API**

| Method | Endpoint | Description |
| ----- | ----- | ----- |
| GET | `/reports/dashboard` | Dashboard Summary |
| GET | `/reports/sales/daily` | Daily Sales |
| GET | `/reports/sales/monthly` | Monthly Sales |
| GET | `/reports/purchases` | Purchase Report |
| GET | `/reports/profit-loss` | Profit/Loss |
| GET | `/reports/low-stock` | Low Stock Report |
| GET | `/reports/expiry` | Expiry Report |
| GET | `/reports/inventory-valuation` | Stock Valuation |
| GET | `/reports/top-selling` | Top Selling Medicines |

## **11\. API Request & Response Examples**

### **11.1 Create Medicine**

POST  
`/api/medicines`

Request:

```
{
  "name": "Paracetamol 500mg",
  "genericNameId": 1,
  "categoryId": 1,
  "manufacturerId": 1,
  "unitId": 1,
  "sku": "MED-0001",
  "barcode": "8901234567890",
  "reorderLevel": 20
}
```

Success: `201 Created`

```
{
  "id": 1,
  "name": "Paracetamol 500mg",
  "sku": "MED-0001",
  "category": "Analgesic",
  "isActive": true
}
```

### **11.2 Create Purchase**

POST  
`/api/purchases`

Request:

```
{
  "supplierId": 1,
  "supplierInvoiceNumber": "SUP-INV-1001",
  "purchaseDate": "2026-11-26",
  "items": [
    {
      "medicineId": 1,
      "batchNumber": "BATCH-A001",
      "quantity": 100,
      "freeQuantity": 10,
      "unitCost": 10.00,
      "sellingPrice": 15.00,
      "manufacturingDate": "2026-10-01",
      "expiryDate": "2027-10-01"
    }
  ],
  "discountAmount": 50,
  "taxAmount": 0
}
```

Success: `201 Created`

```
{
  "id": 1,
  "invoiceNumber": "PUR-2026-0001",
  "supplierId": 1,
  "subTotal": 1000.00,
  "discountAmount": 50.00,
  "taxAmount": 0.00,
  "grandTotal": 950.00,
  "status": "Draft"
}
```

A Purchase Draft has been created here; stock has not increased yet.

### **11.3 Receive Purchase**

POST  
`/api/purchases/1/receive`

```
{
  "receivedAt": "2026-11-26T10:00:00Z"
}
```

Success: `200 OK`

```
{
  "purchaseId": 1,
  "status": "Received",
  "totalReceivedQuantity": 110,
  "message": "Purchase received successfully."
}
```

### **11.4 Create Sale**

POST  
`/api/sales`

Request:

```
{
  "customerId": 1,
  "items": [
    {
      "medicineId": 1,
      "quantity": 10
    }
  ],
  "discountAmount": 10,
  "payments": [
    {
      "method": "Cash",
      "amount": 100
    }
  ]
}
```

Success: `201 Created`

```
{
  "id": 1,
  "invoiceNumber": "SAL-2026-0001",
  "subTotal": 150.00,
  "discountAmount": 10.00,
  "taxAmount": 0.00,
  "grandTotal": 140.00,
  "paidAmount": 100.00,
  "dueAmount": 40.00,
  "status": "PartiallyPaid"
}
```

The client did not send the Unit Price here. The server determined it from the Batch Selling Price.

### **11.5 Low Stock Report**

GET  
`/api/inventory/low-stock`

Response:

```
{
  "items": [
    {
      "medicineId": 1,
      "medicineName": "Paracetamol 500mg",
      "availableQuantity": 12,
      "reorderLevel": 20,
      "status": "LowStock"
    }
  ],
  "totalCount": 1
}
```

### **11.6 Expiry Report**

GET  
`/api/inventory/near-expiry?days=90`

Response:

```
{
  "items": [
    {
      "medicineId": 1,
      "medicineName": "Paracetamol 500mg",
      "batchNumber": "BATCH-A001",
      "availableQuantity": 30,
      "expiryDate": "2027-01-15",
      "daysRemaining": 50
    }
  ],
  "totalCount": 1
}
```

## **12\. Business Rules & Validation**

Incorrect business logic here can directly lead to financial loss and stock inconsistency.

### **12.1 Medicine Rules**

| ID | Rule |
| ----- | ----- |
| MED-01 | Medicine Name Required |
| MED-02 | SKU Unique |
| MED-03 | Category Required |
| MED-04 | ReorderLevel Cannot Be Negative |
| MED-05 | Inactive Medicine Cannot Be Purchased or Sold |
| MED-06 | Medicine with Transaction History Cannot Be Hard Deleted |

### **12.2 Purchase Rules**

| ID | Rule |
| ----- | ----- |
| PUR-01 | Valid Supplier Required |
| PUR-02 | At Least One Purchase Item Required |
| PUR-03 | Quantity Must Be Greater Than Zero |
| PUR-04 | Free Quantity Cannot Be Negative |
| PUR-05 | Purchase Price Cannot Be Negative |
| PUR-06 | Expiry Date Must Be After Manufacturing Date |
| PUR-07 | Draft Purchase Does Not Increase Stock |
| PUR-08 | Only Draft Purchase Can Be Received |
| PUR-09 | Received Purchase Cannot Be Received Again |
| PUR-10 | Cancelled Purchase Cannot Be Received |

### **12.3 Inventory Rules**

| ID | Rule |
| ----- | ----- |
| INV-01 | Stock Cannot Be Negative |
| INV-02 | Expired Batch Cannot Be Sold |
| INV-03 | AvailableQuantity Cannot Exceed Valid Stock |
| INV-04 | Stock Changes Must Generate Ledger Entries |
| INV-05 | Stock Adjustment Requires Reason |
| INV-06 | Historical Stock Transactions Cannot Be Edited |
| INV-07 | Near Expiry Threshold Is Configurable |
| INV-08 | Inactive Medicine Cannot Receive New Purchase |

### **12.4 Sales Rules**

| ID | Rule |
| ----- | ----- |
| SAL-01 | At Least One Item Required |
| SAL-02 | Quantity Must Be Greater Than Zero |
| SAL-03 | Sufficient Stock Required |
| SAL-04 | Expired Batch Cannot Be Allocated |
| SAL-05 | Selling Price Must Come From Server Data |
| SAL-06 | Discount Must Follow Business Policy |
| SAL-07 | Payment Cannot Exceed Allowed Amount |
| SAL-08 | Sale Must Be Atomic |
| SAL-09 | Stock Deduction Must Be Recorded |
| SAL-10 | Sale History Must Be Preserved |
| SAL-11 | Duplicate Sale Request Must Be Prevented |
| SAL-12 | Sale Return Must Reference Original Sale |

### **12.5 Data Validation**

| Field | Validation |
| ----- | ----- |
| Medicine Name | Required, Max 200 |
| SKU | Required, Unique |
| Supplier Name | Required |
| Quantity | Greater than 0 |
| UnitCost | Non-negative Decimal |
| SellingPrice | Non-negative Decimal |
| BatchNumber | Required |
| ManufacturingDate | Valid Date |
| ExpiryDate | After Manufacturing Date |
| Discount | Within Approved Limit |
| Payment Amount | Greater than 0 |

## **13\. Purchase & Sales Status Management**

### **PurchaseStatus**

```
public enum PurchaseStatus
{
    Draft = 1,
    Received = 2,
    Cancelled = 3
}
```

Workflow:

```
Draft
  |
  +------> Received
  |
  +------> Cancelled
```

### **SaleStatus**

```
public enum SaleStatus
{
    Completed = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Cancelled = 4,
    PartiallyReturned = 5,
    Returned = 6
}
```

In production implementation, keeping Sale Status and Payment Status separate is more appropriate.

For instance:

* Sale Status: Completed, Cancelled, PartiallyReturned, Returned.  
* Payment Status: Unpaid, PartiallyPaid, Paid, Refunded.

This allows tracking cases where a Sale is completed but payment remains pending—both aspects are tracked separately.

### **StockTransactionType**

```
public enum StockTransactionType
{
    PurchaseIn = 1,
    SaleOut = 2,
    SaleReturnIn = 3,
    PurchaseReturnOut = 4,
    AdjustmentIn = 5,
    AdjustmentOut = 6,
    ExpiryWriteOff = 7
}
```

Every Stock Movement will include a Reference ID and Reason.

## **14\. Authentication & Role-Based Authorization**

We will reuse the Authentication Architecture from Project-02.

### **14.1 User Roles**

| Role | Permissions |
| ----- | ----- |
| Admin | Full System Access |
| Manager | Medicines, Suppliers, Purchases, Inventory, Reports |
| Cashier | Sales, Customers, Invoice |

### **14.2 Permission Matrix**

| Operation | Admin | Manager | Cashier |
| ----- | ----- | ----- | ----- |
| Manage Medicines | Yes | Yes | View |
| Manage Categories | Yes | Yes | View |
| Manage Suppliers | Yes | Yes | No |
| Create Purchase | Yes | Yes | No |
| Receive Purchase | Yes | Yes | No |
| View Inventory | Yes | Yes | Limited |
| Stock Adjustment | Yes | Yes | No |
| Create Sale | Yes | No | Yes |
| View Sales | Yes | Yes | Own/Allowed |
| Process Return | Yes | Authorized | No |
| View Reports | Yes | Yes | Limited |
| Manage Users | Yes | No | No |
| Manage Roles | Yes | No | No |

In addition to roles, Policy-based Authorization can be utilized as needed.

### **14.3 Example Controller Authorization**

```
[Authorize(Roles = "Admin,Manager")]
[HttpPost]
public async Task<IActionResult> CreatePurchase(
    CreatePurchaseRequest request,
    CancellationToken cancellationToken)
{
    // Purchase business logic
}
```

Cashier:

```
[Authorize(Roles = "Admin,Cashier")]
[HttpPost]
public async Task<IActionResult> CreateSale(
    CreateSaleRequest request,
    CancellationToken cancellationToken)
{
    // Sale business logic
}
```

Role Check alone is not sufficient. Which User can view which Purchase or Sale must be defined using a separate Data Access Policy.

## **15\. DTO Design**

We will not accept Entities directly from the client. Separate DTOs will be used for Requests and Responses.

### **15.1 CreateMedicineRequest**

```
using System.ComponentModel.DataAnnotations;

public record CreateMedicineRequest(
    [Required]
    [StringLength(200)]
    string Name,

    [Required]
    string Sku,

    [Required]
    int CategoryId,

    [Required]
    int GenericNameId,

    [Required]
    int ManufacturerId,

    [Required]
    int UnitId,

    [Range(0, int.MaxValue)]
    int ReorderLevel
);
```

### **15.2 CreatePurchaseRequest**

```
public record CreatePurchaseRequest(
    int SupplierId,
    string SupplierInvoiceNumber,
    DateTime PurchaseDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    List<CreatePurchaseItemRequest> Items
);
```

### **15.3 CreatePurchaseItemRequest**

```
public record CreatePurchaseItemRequest(
    int MedicineId,
    string BatchNumber,
    int Quantity,
    int FreeQuantity,
    decimal UnitCost,
    decimal SellingPrice,
    DateOnly ManufacturingDate,
    DateOnly ExpiryDate
);
```

### **15.4 CreateSaleRequest**

```
public record CreateSaleRequest(
    int? CustomerId,
    decimal DiscountAmount,
    List<CreateSaleItemRequest> Items,
    List<CreatePaymentRequest> Payments
);
```

### **15.5 CreateSaleItemRequest**

```
public record CreateSaleItemRequest(
    int MedicineId,
    int Quantity
);
```

### **15.6 CreatePaymentRequest**

```
public record CreatePaymentRequest(
    PaymentMethod Method,
    decimal Amount
);
```

### **15.7 SaleResponse**

```
public record SaleResponse(
    int Id,
    string InvoiceNumber,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal DueAmount,
    string Status
);
```

**Design Rule:**`UserId`, `CreatedBy`, `UnitCost`, `SellingPrice`, `GrandTotal`, `AvailableQuantity`, and other server-controlled values will not be blindly accepted from the client.

## **16\. Recommended Project Folder Structure**

Continuing from Project-01 and Project-02, we will employ a Layered Architecture.

```
PharmacyManagement/
│
├── PharmacyManagement.sln
│
├── PharmacyManagement.API/
│   │
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── MedicinesController.cs
│   │   ├── CategoriesController.cs
│   │   ├── SuppliersController.cs
│   │   ├── PurchasesController.cs
│   │   ├── InventoryController.cs
│   │   ├── SalesController.cs
│   │   ├── CustomersController.cs
│   │   ├── ReportsController.cs
│   │   └── AdminController.cs
│   │
│   ├── Models/
│   │   ├── ApplicationUser.cs
│   │   ├── Medicine.cs
│   │   ├── Category.cs
│   │   ├── GenericName.cs
│   │   ├── Manufacturer.cs
│   │   ├── Unit.cs
│   │   ├── Supplier.cs
│   │   ├── Purchase.cs
│   │   ├── PurchaseItem.cs
│   │   ├── Batch.cs
│   │   ├── Sale.cs
│   │   ├── SaleItem.cs
│   │   ├── SaleItemBatchAllocation.cs
│   │   ├── Payment.cs
│   │   ├── Customer.cs
│   │   ├── StockTransaction.cs
│   │   └── AuditLog.cs
│   │
│   ├── Enums/
│   │   ├── PurchaseStatus.cs
│   │   ├── SaleStatus.cs
│   │   ├── PaymentStatus.cs
│   │   ├── PaymentMethod.cs
│   │   └── StockTransactionType.cs
│   │
│   ├── DTOs/
│   │   ├── Auth/
│   │   ├── Medicines/
│   │   ├── Suppliers/
│   │   ├── Purchases/
│   │   ├── Inventory/
│   │   ├── Sales/
│   │   ├── Customers/
│   │   └── Reports/
│   │
│   ├── Data/
│   │   ├── ApplicationDbContext.cs
│   │   ├── Configurations/
│   │   └── Seed/
│   │
│   ├── Services/
│   │   ├── Interfaces/
│   │   └── Implementations/
│   │       ├── AuthService.cs
│   │       ├── MedicineService.cs
│   │       ├── SupplierService.cs
│   │       ├── PurchaseService.cs
│   │       ├── InventoryService.cs
│   │       ├── SaleService.cs
│   │       ├── PaymentService.cs
│   │       └── ReportService.cs
│   │
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs
│   │
│   ├── Migrations/
│   ├── Program.cs
│   ├── appsettings.json
│   └── PharmacyManagement.API.csproj
│
├── PharmacyManagement.Tests/
│   ├── Unit/
│   ├── Integration/
│   ├── BusinessLogic/
│   ├── Inventory/
│   └── PharmacyManagement.Tests.csproj
│
├── docs/
│   ├── database-schema.md
│   ├── api-endpoints.md
│   ├── business-rules.md
│   └── workflows.md
│
├── postman/
│   └── PharmacyManagement.postman_collection.json
│
├── .gitignore
└── README.md
```

### **Architecture Decision**

Repository Pattern will not be mandatory here. EF Core's `DbContext` already functions as a Unit of Work and `DbSet` provides repository-like functionality.

Queries and transactions will be managed inside Business Services. This reduces unnecessary abstraction and makes critical business logic easier to test.

## **17\. Required NuGet Packages**

| Package | Purpose |
| ----- | ----- |
| Microsoft.EntityFrameworkCore.SqlServer | SQL Server |
| Microsoft.EntityFrameworkCore.Design | Migration |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | Identity |
| Microsoft.AspNetCore.Authentication.JwtBearer | JWT |
| Swashbuckle.AspNetCore | Swagger |
| Microsoft.NET.Test.Sdk | Test Runner |
| xunit | Unit Testing |
| xunit.runner.visualstudio | Test Adapter |
| Microsoft.AspNetCore.Mvc.Testing | Integration Testing |

All EF Core packages should be kept on the same major version.

### **Installation Commands**

```
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.*
```

```
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.*
```

```
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 9.*
```

```
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 9.*
```

```
dotnet add package Swashbuckle.AspNetCore
```

EF Core CLI:

```
dotnet tool install --global dotnet-ef --version 9.*
```

## **18\. Database Indexing & Performance**

In this project, query performance for Medicine, Batch, Purchase, Sales, and Reports is critical.

### **Recommended Indexes**

| Table | Column(s) | Purpose |
| ----- | ----- | ----- |
| Medicines | SKU | Unique Lookup |
| Medicines | Name | Search |
| Batches | MedicineId, ExpiryDate | FEFO Allocation |
| Batches | AvailableQuantity | Stock Lookup |
| Purchases | SupplierId, PurchaseDate | Purchase Report |
| Purchases | InvoiceNumber | Unique Lookup |
| Sales | InvoiceNumber | Unique Lookup |
| Sales | SaleDate | Sales Report |
| SaleItems | MedicineId | Medicine Sales Analysis |
| StockTransactions | MedicineId, CreatedAt | Stock Ledger |

### **Performance Rules**

1. Use `AsNoTracking()` for read-only queries.  
2. Use `Select()` projections for required columns.  
3. Pagination is mandatory.  
4. Avoid N+1 queries.  
5. Use database aggregation for large reports.  
6. Avoid unnecessary `Include()` calls.  
7. Use Composite Indexes for Stock Allocation Queries.  
8. Inspect Execution Plans.  
9. Use `CancellationToken` with queries.  
10. Measure performance of frequently used queries.

## **19\. Error Handling Strategy**

We will use a consistent `ProblemDetails` response format.

Example:

```
{
  "title": "Insufficient Stock",
  "status": 409,
  "detail": "Requested quantity exceeds available stock."
}
```

### **HTTP Status Codes**

| Code | Meaning | Example |
| ----- | ----- | ----- |
| 200 | OK | GET / Successful Operation |
| 201 | Created | Create Medicine |
| 204 | No Content | Update / Delete |
| 400 | Bad Request | Validation Failure |
| 401 | Unauthorized | Invalid JWT |
| 403 | Forbidden | Role Restriction |
| 404 | Not Found | Medicine Not Found |
| 409 | Conflict | Insufficient Stock |
| 422 | Unprocessable Entity | Invalid Business State |
| 500 | Internal Server Error | Unexpected Exception |

Use 400, 409, or 422 where appropriate according to HTTP semantics. Do not use a single status code for all business errors.

## **20\. Testing Strategy**

Testing will be especially critical for this project since stock and financial data are involved.

### **20.1 Medicine Tests**

| ID | Test Scenario | Expected |
| ----- | ----- | ----- |
| MED-T01 | Create Medicine | 201 |
| MED-T02 | Duplicate SKU | 409 |
| MED-T03 | Missing Name | 400 |
| MED-T04 | Invalid Category | 400 |
| MED-T05 | Get Medicine | 200 |

### **20.2 Purchase Tests**

| ID | Test Scenario | Expected |
| ----- | ----- | ----- |
| PUR-T01 | Create Purchase Draft | 201 |
| PUR-T02 | Invalid Supplier | 400 |
| PUR-T03 | Receive Purchase | 200 |
| PUR-T04 | Stock In | Correct Quantity |
| PUR-T05 | Receive Same Purchase Again | 409 |
| PUR-T06 | Cancel Draft | Success |
| PUR-T07 | Receive Cancelled Purchase | 409 |

### **20.3 Inventory Tests**

| ID | Test Scenario | Expected |
| ----- | ----- | ----- |
| INV-T01 | Get Current Stock | 200 |
| INV-T02 | Low Stock Detection | Correct Result |
| INV-T03 | Expired Batch Detection | Correct Result |
| INV-T04 | Near Expiry Detection | Correct Result |
| INV-T05 | Negative Stock Adjustment | Rejected |
| INV-T06 | Stock Ledger | Correct History |

### **20.4 Sales Tests**

| ID | Test Scenario | Expected |
| ----- | ----- | ----- |
| SAL-T01 | Valid Sale | 201 |
| SAL-T02 | Insufficient Stock | 409 |
| SAL-T03 | Expired Batch | Rejected |
| SAL-T04 | FEFO Allocation | Correct Batch |
| SAL-T05 | Stock Deduction | Correct Quantity |
| SAL-T06 | Payment Calculation | Correct Amount |
| SAL-T07 | Invalid Discount | 400 |
| SAL-T08 | Duplicate Request | No Duplicate Sale |
| SAL-T09 | Transaction Failure | Rollback |
| SAL-T10 | Concurrent Sale | No Overselling |

### **20.5 Critical Integration Test**

**Purchase → Stock → Sale → Profit**

1. Purchase 100 Units of Medicine.  
2. Receive Purchase and verify Stock is 100\.  
3. Sell 15 Units.  
4. Verify Batch Stock is 85\.  
5. Verify Purchase and Sale entries in Stock Ledger.  
6. Verify COGS and Gross Profit calculations.  
7. Intentionally fail a Sale Operation to verify Rollback.

Expected: Stock & Financial Consistency

Do not use the EF Core InMemory Provider as the sole database testing tool. Use SQL Server Integration Tests to verify transactions, locking, and query behaviors.

## **21\. Development Roadmap — ৩০টি Hands-on Session**

We will build this project across 30 sessions.

Each session will include:

* Detailed Lesson  
* Business Scenario  
* C\# Implementation  
* Database Design  
* API Development  
* Postman Testing  
* Expected Output  
* Assignment  
* Code Review

| Session | Topic | Expected Outcome |
| ----- | ----- | ----- |
| 01 | Project Setup & Architecture | .NET Solution |
| 02 | Database Design & ERD | Database Schema |
| 03 | Identity & JWT | Authentication |
| 04 | Role-Based Authorization | Admin/Manager/Cashier |
| 05 | Medicine Entity & CRUD | Medicine API |
| 06 | Category & Generic Management | Master Data API |
| 07 | Manufacturer & Unit Management | Master Data API |
| 08 | Supplier Management | Supplier API |
| 09 | Purchase Entity Design | Purchase Models |
| 10 | Purchase DTO & Validation | Purchase Request |
| 11 | Purchase Service | Purchase Business Logic |
| 12 | Purchase Receive & GRN | Stock In |
| 13 | Batch Management | Batch API |
| 14 | Stock Ledger | Stock History |
| 15 | Stock Calculation | Inventory Logic |
| 16 | Expiry & Low Stock | Inventory Reports |
| 17 | FEFO Allocation | Batch Selection |
| 18 | Sale Entity & DTO | Sales Models |
| 19 | Sales Calculation | Financial Logic |
| 20 | Sales Processing | Sales API |
| 21 | Database Transactions | Atomic Sale |
| 22 | Concurrency Control | No Overselling |
| 23 | Payment Management | Payment API |
| 24 | Customer Management | Customer API |
| 25 | Sale Return | Return Workflow |
| 26 | Dashboard & Sales Reports | Reports API |
| 27 | Profit/Loss & Inventory Valuation | Financial Reports |
| 28 | Error Handling & Performance | Production Quality |
| 29 | Unit, Integration & Security Testing | Test Suite |
| 30 | GitHub, Documentation & Deployment | Portfolio-ready API |

## **22\. Project Acceptance Criteria**

V1.0 is complete once all the following criteria are met.

**V1.0 Acceptance Checklist**

# **0/27**

**Medicine Management**

Medicine CRUD Completed  
Category, Generic, and Manufacturer Management  
Unique SKU and Validation

**Purchase Management**

Supplier Management  
Create Purchase Draft  
Purchase Receive and GRN  
Batch Creation and Stock In

**Inventory Management**

Batch-wise Stock Tracking  
FEFO Allocation  
Expiry and Low Stock Alert  
Stock Adjustment and Ledger

**Sales Management**

Multi-item Sales  
Atomic Transaction  
Stock Deduction  
Payment & Due Calculation  
Sale Return

**Reports & Security**

Sales and Purchase Reports  
Profit/Loss Report  
Inventory Valuation  
JWT and Role Authorization  
Audit Logging

**Testing & Delivery**

Unit Tests  
SQL Server Integration Tests  
Concurrency Tests  
Swagger Documentation  
Postman Collection  
GitHub README

## **23\. GitHub Repository & Fiverr Portfolio**

### **GitHub Repository**

**Repository Name:**

```
pharmacy-inventory-sales-api
```

**Repository Description:**

```
A comprehensive Pharmacy Inventory and Sales REST API
built with ASP.NET Core, C#, Entity Framework Core,
and Microsoft SQL Server.

Features include Medicine Management, Supplier & Purchase
Management, Batch Tracking, FEFO Inventory Allocation,
Sales Processing, Stock Ledger, and Financial Reports.
```

### **GitHub Repository Deliverables**

| Deliverable | Description |
| ----- | ----- |
| Source Code | Complete ASP.NET Core API |
| Database Schema | ERD & SQL Relationships |
| Swagger | API Documentation |
| Postman | API Collection |
| Test Suite | Unit & Integration Tests |
| Business Rules | Purchase & Sales Workflow |
| README | Installation & Usage Guide |
| Screenshots | Swagger & Postman |
| Demo Data | Sample Pharmacy Records |

### **Fiverr Portfolio Project Description**

You can use the following Description once the project is completed and verified.

# **Pharmacy Inventory & Sales REST API**

Developed a comprehensive Pharmacy Inventory and Sales REST API using ASP.NET Core, C\#, Entity Framework Core, and Microsoft SQL Server.

### **Key Features**

* Medicine, Category, and Manufacturer Management  
* Supplier and Purchase Management  
* Goods Received Note (GRN)  
* Batch-wise Inventory Management  
* FEFO-based Stock Allocation  
* Medicine Expiry Tracking  
* Sales and Invoice Processing  
* Stock Ledger and Adjustments  
* Payment and Due Management  
* Sales, Purchase, and Profit/Loss Reports  
* JWT Authentication and Role-Based Authorization  
* Database Transactions and Concurrency Control  
* Swagger API Documentation

### **Technology Stack**

C\#, ASP.NET Core, Entity Framework Core, SQL Server, ASP.NET Core Identity, JWT, LINQ, Swagger, Postman, and xUnit.

**Project Type:** Backend REST API Development

## **24\. Deployment Strategy**

Deploy the API after completing development.

| Environment | Purpose |
| ----- | ----- |
| Local Development | VS Code |
| Database | SQL Server |
| Testing | Postman |
| Source Control | GitHub |
| Hosting | ASP.NET-compatible Hosting |
| CI/CD | GitHub Actions |

During deployment:

1. Configure Production Connection String.  
2. Configure JWT Secret.  
3. Enable HTTPS.  
4. Apply Database Migrations.  
5. Configure Admin Bootstrap.  
6. Configure Swagger Access Policy.  
7. Health Check Endpoint.  
8. Production Logging.  
9. Database Backup Strategy.  
10. API Smoke Test.

Do not blindly use `TrustServerCertificate=True` in production; properly configure the Database TLS Certificate.

## **25\. Future Enhancements — Version 2.0**

Once V1.0 is complete, more advanced features can be added.

| Feature | Purpose |
| ----- | ----- |
| Multi-Branch Pharmacy | Multiple Store Management |
| Barcode Scanner Integration | Faster Medicine Search |
| Purchase Return | Supplier Return |
| Advanced Customer Credit | Customer Due Management |
| Prescription Management | Prescription Records |
| Notification System | Expiry & Low Stock Alerts |
| PDF Invoice | Invoice Export |
| Excel Export | Business Reports |
| Dashboard Analytics | Business Intelligence |
| Docker | Containerization |
| CI/CD | Automated Deployment |
| Redis | Caching |
| Background Jobs | Scheduled Expiry Alerts |

**Scope Note:** Prior to implementing Prescription Management or Regulatory Rules for Medicine Sales, verify local pharmacy regulations and approved business requirements. V1.0 of this project is not a Clinical Decision or Prescription Validation System.

## **26\. Project-01, Project-02 ও Project-03: Skill Progression**

Together, these three projects will demonstrate a clear skill progression in your backend development portfolio.

| Skill | Project 01 | Project 02 | Project 03 |
| ----- | ----- | ----- | ----- |
| REST API Design | Yes | Yes | Yes |
| CRUD | Yes | Yes | Yes |
| SQL Server | Yes | Yes | Yes |
| EF Core | Yes | Yes | Yes |
| DTO & Validation | Yes | Yes | Yes |
| Layered Architecture | Yes | Yes | Yes |
| JWT Authentication | — | Yes | Yes |
| RBAC | — | Yes | Yes |
| User-specific Access | — | Yes | Yes |
| Complex Relationships | Basic | Intermediate | Advanced |
| Business Logic | Basic | Intermediate | Advanced |
| Database Transactions | Basic | Intermediate | Advanced |
| Concurrency Control | — | — | Yes |
| Inventory Management | — | — | Yes |
| Financial Calculation | — | — | Yes |
| Reporting & Analytics | Basic | Basic | Advanced |

## **27\. Fiverr-এর জন্য এই তিনটি Project কেন গুরুত্বপূর্ণ?**

You want to work on this Fiverr Gig:

**I will develop your restful asp dot net web API backend**

These three projects will showcase three distinct types of client requirements.

**Project 01 — Blog Management API**

Foundation  
Client Requirement: CRUD API, Database Integration, Blog Backend, REST API.

**Project 02 — Task Management API**

Security  
Client Requirement: Authentication, JWT, RBAC, User Management, Secure API.

**Project 03 — Pharmacy API**

Business Logic  
Client Requirement: Inventory, Purchase, Sales, Database Transactions, Reports.

By properly building and testing these three projects, you can present yourself not just as an API CRUD Developer, but as a business-oriented Backend API Developer.

## **28\. Final Project Definition**

# **Pharmacy Inventory & Sales API**

# **V1.0 Specification Defined**

Intermediate → Advanced Backend Engineering Project

| Specification | Decision |
| ----- | ----- |
| Framework | ASP.NET Core 9 |
| Language | C\# |
| Database | SQL Server |
| ORM | EF Core 9 |
| Authentication | ASP.NET Core Identity |
| Authorization | JWT \+ RBAC |
| Architecture | Layered Architecture |
| Inventory | Batch-wise |
| Stock Allocation | FEFO |
| Transaction | EF Core \+ SQL Server |
| Testing | xUnit \+ Postman |
| API Documentation | Swagger |
| Development Sessions | 30 |

**Primary Engineering Goals**

* Business Logic Accuracy  
* Database Consistency  
* Secure API Design  
* Atomic Sales Processing  
* Concurrency Protection  
* Financial Calculation  
* Production-oriented Testing

### **Important Recommendations**

Do not attempt to implement all modules at once from the beginning.

In particular, understand the relationships and business rules among Purchase, Batch, Stock, and Sales before proceeding.

These three principles must never be compromised during development:

1. **Stock Consistency:** Stock must never increase or decrease erroneously.  
2. **Financial Accuracy:** Purchase Cost, Selling Price, Discount, Payment, and Profit must be accurate.  
3. **Transaction Integrity:** If a critical operation in Sale or Purchase fails, incomplete data must not be saved.

