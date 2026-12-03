/* IVT
 * @Project : hisnguonmo
 * Copyright (C) 2026 INVENTEC
 */

namespace MPS.Processor.Mps000529
{
    /// <summary>
    /// Nhóm nhà cung cấp trên Phiếu dự trù cung ứng (vùng "__Suppliers__")
    /// </summary>
    public class Mps000529SupplierADO
    {
        public long SUPPLIER_KEY { get; set; }
        public int STT { get; set; }
        public string SUPPLIER_CODE { get; set; }
        public string SUPPLIER_NAME { get; set; }
        public int LINE_COUNT { get; set; }
        public decimal SUM_TOTAL_PRICE { get; set; }
        public decimal SUM_VAT_PRICE { get; set; }
        public decimal SUM_TOTAL_PRICE_WITH_VAT { get; set; }
    }
}
