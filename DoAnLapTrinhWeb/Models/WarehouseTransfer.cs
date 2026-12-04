using System;
using System.Collections.Generic;

namespace DoAnLapTrinhWeb.Models
{
    public class WarehouseTransfer
    {
        public Guid Id { get; set; }
        public int Number { get; set; }
        public string Source { get; set; }
        public string Destination { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Note { get; set; }
        public List<WarehouseTransferLot> Lots { get; set; }
    }

    public class WarehouseTransferLot
    {
        public int Id { get; set; }
        public string IngredientId { get; set; }
        public string Ingredient { get; set; }
        public string Unit { get; set; }
        public string Batch { get; set; }
        public DateTime Expiry { get; set; }
        public decimal Quantity { get; set; }
    }
}
