using System;

namespace DoAnLapTrinhWeb.Models
{
    public sealed class InventoryLot
    {
        public int Id { get; set; }
        public string Warehouse { get; set; }
        public string Ingredient { get; set; }
        public string Unit { get; set; }
        public string Batch { get; set; }
        public DateTime? Expiry { get; set; }
        public decimal Remaining { get; set; }
        public string PurchaseOrderId { get; set; }
    }

    public sealed class InventoryLotIssue
    {
        public DateTime IssuedAt { get; set; }
        public string OrderId { get; set; }
        public string Warehouse { get; set; }
        public string Ingredient { get; set; }
        public string Unit { get; set; }
        public string Batch { get; set; }
        public DateTime? Expiry { get; set; }
        public decimal Quantity { get; set; }
        public string Reason { get; set; }
    }
}
