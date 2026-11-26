namespace PharmacyManagement.API.Enums;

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
